using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Notifications;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Mihira.App.ViewModels;

namespace Mihira.App.Views;

public partial class MainWindow : Window
{
    private TrayIcon? _tray;

    public MainWindow()
    {
        InitializeComponent();
        Opened += OnOpened;
        Closing += OnClosing;
        PropertyChanged += (_, e) =>
        {
            if (e.Property == WindowStateProperty && WindowState == WindowState.Minimized)
                Hide();
        };
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
            return;

        vm.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainWindowViewModel.正在加载) && !vm.正在加载 && vm.服务 is not null)
            {
                try
                {
                    if (Application.Current is App app)
                        app.应用主题(vm.服务.Settings.Current.Theme);
                }
                catch
                {
                }

                try
                {
                    var s = vm.服务.Settings.Current;
                    if (s.WindowWidth is > 0 && s.WindowHeight is > 0)
                    {
                        Width = s.WindowWidth.Value;
                        Height = s.WindowHeight.Value;
                    }
                    if (s.WindowX.HasValue && s.WindowY.HasValue)
                        Position = new PixelPoint((int)s.WindowX.Value, (int)s.WindowY.Value);
                }
                catch
                {
                }

                try
                {
                    InitTray(vm);
                }
                catch
                {
                }
            }
        };

        vm.初始化命令.Execute(null);
    }

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        try
        {
            if (DataContext is not MainWindowViewModel vm || vm.服务 is null)
                return;

            var s = vm.服务.Settings.Current;
            s.WindowWidth = Width;
            s.WindowHeight = Height;
            s.WindowX = Position.X;
            s.WindowY = Position.Y;
            _ = vm.服务.Settings.SaveAsync(CancellationToken.None);
        }
        catch
        {
        }
    }

    private void InitTray(MainWindowViewModel vm)
    {
        if (_tray is not null)
            return;

        _tray = new TrayIcon
        {
            ToolTipText = "Mihira",
            Icon = new WindowIcon("Assets/avalonia-logo.ico"),
            IsVisible = true
        };

        var menu = new NativeMenu();
        var show = new NativeMenuItem("显示/隐藏");
        show.Click += (_, _) =>
        {
            if (IsVisible)
                Hide();
            else
            {
                Show();
                Activate();
            }
        };

        var start = new NativeMenuItem("启动内核");
        start.Click += async (_, _) =>
        {
            if (vm.服务 is null)
                return;
            await vm.服务.Kernel.启动Async(CancellationToken.None).ConfigureAwait(false);
        };

        var stop = new NativeMenuItem("停止内核");
        stop.Click += async (_, _) =>
        {
            if (vm.服务 is null)
                return;
            await vm.服务.Kernel.停止Async(CancellationToken.None).ConfigureAwait(false);
        };

        var exit = new NativeMenuItem("退出");
        exit.Click += (_, _) =>
        {
            try
            {
                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                    desktop.Shutdown();
            }
            catch
            {
            }
        };

        menu.Items.Add(show);
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(start);
        menu.Items.Add(stop);
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(exit);
        _tray.Menu = menu;
    }
}
