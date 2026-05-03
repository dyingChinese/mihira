using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Mihira.App.Ui;
using Mihira.App.ViewModels;
using Mihira.App.Views;

namespace Mihira.App;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                try
                {
                    var owner = AppWindowLocator.GetMainWindow();
                    if (owner is not null)
                        _ = MessageBoxWindow.ShowAsync(owner, "错误", $"发生未处理异常：{e.ExceptionObject}");
                }
                catch
                {
                }
            };

            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                try { e.SetObserved(); } catch { }
            };

            desktop.MainWindow = new MainWindow { DataContext = new MainWindowViewModel() };
        }

        base.OnFrameworkInitializationCompleted();
    }

    public void 应用主题(string theme)
    {
        RequestedThemeVariant = theme switch
        {
            "浅色" => ThemeVariant.Light,
            "深色" => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
    }
}
