using System.Diagnostics;
using Avalonia.Threading;
using Mihira.App.Mvvm;
using Mihira.App.Ui;
using Mihira.Core;
using Mihira.Core.Config;

namespace Mihira.App.ViewModels;

public sealed class SettingsViewModel : PageViewModelBase
{
    private readonly AppServices _services;
    private string _主题 = "跟随系统";
    private int _备份数量 = 10;
    private int _订阅间隔小时 = 12;
    private bool _系统代理;
    private bool _开机自启;

    public SettingsViewModel(AppServices services)
    {
        _services = services;
        _主题 = _services.Settings.Current.Theme;
        _备份数量 = _services.Settings.Current.BackupKeepCount;
        _订阅间隔小时 = _services.Settings.Current.SubscriptionUpdateHours;
        _系统代理 = _services.Settings.Current.EnableSystemProxy;
        _开机自启 = _services.Settings.Current.EnableAutoStart;

        保存命令 = new AsyncRelayCommand(SaveAsync);
        打开数据目录命令 = new AsyncRelayCommand(OpenDataDirAsync);
        应用系统代理命令 = new AsyncRelayCommand(ApplyProxyAsync);
        应用开机自启命令 = new AsyncRelayCommand(ApplyAutoStartAsync);
    }

    public override string 标题 => "设置";

    public IReadOnlyList<string> 主题列表 { get; } = new[] { "跟随系统", "浅色", "深色" };

    public string 主题
    {
        get => _主题;
        set => SetProperty(ref _主题, value);
    }

    public int 备份保留数量
    {
        get => _备份数量;
        set => SetProperty(ref _备份数量, value);
    }

    public int 订阅更新间隔小时
    {
        get => _订阅间隔小时;
        set => SetProperty(ref _订阅间隔小时, value);
    }

    public bool 系统代理
    {
        get => _系统代理;
        set => SetProperty(ref _系统代理, value);
    }

    public bool 开机自启
    {
        get => _开机自启;
        set => SetProperty(ref _开机自启, value);
    }

    public string 下载地址Windows
    {
        get => _services.Settings.Current.KernelDownloadUrlWindows;
        set => _services.Settings.Current.KernelDownloadUrlWindows = value;
    }

    public string 下载地址macOS
    {
        get => _services.Settings.Current.KernelDownloadUrlMacOS;
        set => _services.Settings.Current.KernelDownloadUrlMacOS = value;
    }

    public string 下载地址Linux
    {
        get => _services.Settings.Current.KernelDownloadUrlLinux;
        set => _services.Settings.Current.KernelDownloadUrlLinux = value;
    }

    public AsyncRelayCommand 保存命令 { get; }
    public AsyncRelayCommand 打开数据目录命令 { get; }
    public AsyncRelayCommand 应用系统代理命令 { get; }
    public AsyncRelayCommand 应用开机自启命令 { get; }

    private async Task SaveAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;

        try
        {
            _services.Settings.Current.Theme = 主题;
            _services.Settings.Current.BackupKeepCount = Math.Clamp(备份保留数量, 1, 50);
            _services.Settings.Current.SubscriptionUpdateHours = Math.Clamp(订阅更新间隔小时, 1, 168);
            _services.Settings.Current.EnableSystemProxy = 系统代理;
            _services.Settings.Current.EnableAutoStart = 开机自启;
            var r = await _services.Settings.SaveAsync(ct).ConfigureAwait(false);
            await MessageBoxWindow.ShowAsync(owner, r.Success ? "提示" : "错误", r.Message);
        }
        catch (Exception ex)
        {
            await MessageBoxWindow.ShowAsync(owner, "错误", $"保存设置失败：{ex.Message}");
        }
    }

    private async Task OpenDataDirAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;

        try
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mihira");
            await Task.Run(() =>
            {
                if (OperatingSystem.IsWindows())
                    Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
                else if (OperatingSystem.IsMacOS())
                    Process.Start("open", path);
                else
                    Process.Start("xdg-open", path);
            }, ct);
        }
        catch (Exception ex)
        {
            await MessageBoxWindow.ShowAsync(owner, "错误", $"打开目录失败：{ex.Message}");
        }
    }

    private async Task ApplyProxyAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;

        try
        {
            if (!_services.SystemIntegration.系统代理可用)
            {
                await MessageBoxWindow.ShowAsync(owner, "提示", "当前系统暂不支持自动设置系统代理，可能需要手动配置或权限。");
                return;
            }

            var port = 7890;
            var cfgPath = _services.Settings.Current.ActiveConfigPath;
            if (!string.IsNullOrWhiteSpace(cfgPath))
            {
                var load = await _services.Config.LoadAsync(cfgPath, ct).ConfigureAwait(false);
                if (load.Doc is not null)
                    port = load.Doc.获取代理端口() ?? port;
            }

            var server = $"127.0.0.1:{port}";
            var r = await _services.SystemIntegration.设置系统代理Async(系统代理, server, ct).ConfigureAwait(false);
            await MessageBoxWindow.ShowAsync(owner, r.Success ? "提示" : "错误", r.Message);

            _services.Settings.Current.EnableSystemProxy = 系统代理;
            await _services.Settings.SaveAsync(ct).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await MessageBoxWindow.ShowAsync(owner, "错误", $"设置系统代理失败：{ex.Message}");
        }
    }

    private async Task ApplyAutoStartAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;

        try
        {
            if (!_services.SystemIntegration.开机自启可用)
            {
                await MessageBoxWindow.ShowAsync(owner, "提示", "当前系统暂不支持自动配置开机自启，可能需要手动配置或权限。");
                return;
            }

            var exe = Environment.ProcessPath ?? "";
            if (string.IsNullOrWhiteSpace(exe))
            {
                await MessageBoxWindow.ShowAsync(owner, "错误", "无法获取当前程序路径。");
                return;
            }

            var r = await _services.SystemIntegration.设置开机自启Async(开机自启, exe, ct).ConfigureAwait(false);
            await MessageBoxWindow.ShowAsync(owner, r.Success ? "提示" : "错误", r.Message);

            _services.Settings.Current.EnableAutoStart = 开机自启;
            await _services.Settings.SaveAsync(ct).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await MessageBoxWindow.ShowAsync(owner, "错误", $"设置开机自启失败：{ex.Message}");
        }
    }
}

