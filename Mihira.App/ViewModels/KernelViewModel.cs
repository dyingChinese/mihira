using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Mihira.App.Mvvm;
using Mihira.App.Ui;
using Mihira.Core;

namespace Mihira.App.ViewModels;

public sealed class KernelViewModel : PageViewModelBase
{
    private readonly AppServices _services;
    private string _内核路径 = "";
    private string _状态 = "未知";
    private double _下载进度;
    private string _下载提示 = "";

    public KernelViewModel(AppServices services)
    {
        _services = services;
        _内核路径 = _services.Kernel.获取内核路径();
        刷新命令 = new AsyncRelayCommand(RefreshAsync);
        选择内核命令 = new AsyncRelayCommand(ChooseKernelAsync);
        下载内核命令 = new AsyncRelayCommand(DownloadAsync);
        启动命令 = new AsyncRelayCommand(StartAsync);
        停止命令 = new AsyncRelayCommand(StopAsync);
        重启命令 = new AsyncRelayCommand(RestartAsync);
        _ = RefreshAsync(CancellationToken.None);
    }

    public override string 标题 => "内核";

    public string 内核路径
    {
        get => _内核路径;
        set => SetProperty(ref _内核路径, value);
    }

    public string 状态
    {
        get => _状态;
        private set => SetProperty(ref _状态, value);
    }

    public double 下载进度
    {
        get => _下载进度;
        private set => SetProperty(ref _下载进度, value);
    }

    public string 下载提示
    {
        get => _下载提示;
        private set => SetProperty(ref _下载提示, value);
    }

    public AsyncRelayCommand 刷新命令 { get; }
    public AsyncRelayCommand 选择内核命令 { get; }
    public AsyncRelayCommand 下载内核命令 { get; }
    public AsyncRelayCommand 启动命令 { get; }
    public AsyncRelayCommand 停止命令 { get; }
    public AsyncRelayCommand 重启命令 { get; }

    private async Task RefreshAsync(CancellationToken ct)
    {
        await _services.Kernel.RefreshStatusAsync(ct).ConfigureAwait(false);
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            内核路径 = _services.Kernel.获取内核路径();
            状态 = _services.Kernel.状态说明;
        });
    }

    private async Task ChooseKernelAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;

        try
        {
            var result = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "选择 Mihomo 内核文件",
                AllowMultiple = false
            });

            var file = result.FirstOrDefault();
            if (file is null)
                return;

            var path = file.Path.LocalPath;
            _services.Settings.Current.KernelPath = path;
            var save = await _services.Settings.SaveAsync(ct).ConfigureAwait(false);
            if (!save.Success)
                await MessageBoxWindow.ShowAsync(owner, "提示", save.Message);

            await RefreshAsync(ct).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await MessageBoxWindow.ShowAsync(owner, "错误", $"选择内核失败：{ex.Message}");
        }
    }

    private async Task DownloadAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;

        下载进度 = 0;
        下载提示 = "正在下载...";
        var progress = new Progress<double>(p =>
        {
            下载进度 = p;
            下载提示 = $"下载进度：{p:P0}";
        });

        var r = await _services.Kernel.下载内核Async(progress, ct).ConfigureAwait(false);
        await MessageBoxWindow.ShowAsync(owner, r.Success ? "提示" : "错误", r.Message);
        下载提示 = "";
        await RefreshAsync(ct).ConfigureAwait(false);
    }

    private async Task StartAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;
        var r = await _services.Kernel.启动Async(ct).ConfigureAwait(false);
        await MessageBoxWindow.ShowAsync(owner, r.Success ? "提示" : "错误", r.Message);
        await RefreshAsync(ct).ConfigureAwait(false);
    }

    private async Task StopAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;
        var r = await _services.Kernel.停止Async(ct).ConfigureAwait(false);
        await MessageBoxWindow.ShowAsync(owner, r.Success ? "提示" : "错误", r.Message);
        await RefreshAsync(ct).ConfigureAwait(false);
    }

    private async Task RestartAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;
        var r = await _services.Kernel.重启Async(ct).ConfigureAwait(false);
        await MessageBoxWindow.ShowAsync(owner, r.Success ? "提示" : "错误", r.Message);
        await RefreshAsync(ct).ConfigureAwait(false);
    }
}

