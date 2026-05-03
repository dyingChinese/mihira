using System.Collections.ObjectModel;
using Avalonia.Threading;
using Mihira.App.Mvvm;
using Mihira.Core;

namespace Mihira.App.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private AppServices? _services;
    private bool _isLoading = true;
    private string _loadingText = "正在初始化...";
    private string? _errorText;
    private PageViewModelBase? _currentPage;
    private NavItem? _selectedNav;

    public ObservableCollection<NavItem> 导航项 { get; } = new();

    public AppServices? 服务 => _services;

    public bool 正在加载
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public string 加载提示
    {
        get => _loadingText;
        private set => SetProperty(ref _loadingText, value);
    }

    public string? 错误提示
    {
        get => _errorText;
        private set => SetProperty(ref _errorText, value);
    }

    public PageViewModelBase? 当前页面
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    public NavItem? 当前导航
    {
        get => _selectedNav;
        set
        {
            if (SetProperty(ref _selectedNav, value) && value is not null)
                当前页面 = value.Page;
        }
    }

    public AsyncRelayCommand 初始化命令 { get; }

    public MainWindowViewModel()
    {
        初始化命令 = new AsyncRelayCommand(InitializeAsync);
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        try
        {
            错误提示 = null;
            正在加载 = true;
            加载提示 = "正在加载设置...";

            _services = await Bootstrap.CreateAsync(cancellationToken).ConfigureAwait(false);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                导航项.Clear();
                var overview = new OverviewViewModel(_services);
                var kernel = new KernelViewModel(_services);
                var config = new ConfigViewModel(_services);
                var subs = new SubscriptionsViewModel(_services);
                var logs = new LogsViewModel(_services);
                var settings = new SettingsViewModel(_services);

                导航项.Add(new NavItem("概览", overview));
                导航项.Add(new NavItem("内核", kernel));
                导航项.Add(new NavItem("配置", config));
                导航项.Add(new NavItem("订阅", subs));
                导航项.Add(new NavItem("日志", logs));
                导航项.Add(new NavItem("设置", settings));

                当前导航 = 导航项.FirstOrDefault();
            });

            await _services.Kernel.RefreshStatusAsync(cancellationToken).ConfigureAwait(false);

            正在加载 = false;
        }
        catch (OperationCanceledException)
        {
            错误提示 = "初始化已取消。";
            正在加载 = false;
        }
        catch (Exception ex)
        {
            错误提示 = $"初始化失败：{ex.Message}";
            正在加载 = false;
        }
    }

    public sealed class NavItem
    {
        public NavItem(string title, PageViewModelBase page)
        {
            标题 = title;
            Page = page;
        }

        public string 标题 { get; }
        public PageViewModelBase Page { get; }
    }
}

