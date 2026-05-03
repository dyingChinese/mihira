using Avalonia.Threading;
using Mihira.App.Mvvm;
using Mihira.Core;
using Mihira.Core.Config;

namespace Mihira.App.ViewModels;

public sealed class OverviewViewModel : PageViewModelBase
{
    private readonly AppServices _services;
    private string _内核状态 = "未知";
    private string _代理端口 = "-";
    private string _运行模式 = "-";
    private string _系统代理 = "-";

    public OverviewViewModel(AppServices services)
    {
        _services = services;
        刷新命令 = new AsyncRelayCommand(刷新Async);
        启动命令 = new AsyncRelayCommand(async ct =>
        {
            await _services.Kernel.启动Async(ct).ConfigureAwait(false);
            await RefreshAsync(ct).ConfigureAwait(false);
        });
        停止命令 = new AsyncRelayCommand(async ct =>
        {
            await _services.Kernel.停止Async(ct).ConfigureAwait(false);
            await RefreshAsync(ct).ConfigureAwait(false);
        });
        重启命令 = new AsyncRelayCommand(async ct =>
        {
            await _services.Kernel.重启Async(ct).ConfigureAwait(false);
            await RefreshAsync(ct).ConfigureAwait(false);
        });
        _ = 刷新Async(CancellationToken.None);
    }

    public override string 标题 => "概览";

    public string 内核状态
    {
        get => _内核状态;
        private set => SetProperty(ref _内核状态, value);
    }

    public string 代理端口
    {
        get => _代理端口;
        private set => SetProperty(ref _代理端口, value);
    }

    public string 运行模式
    {
        get => _运行模式;
        private set => SetProperty(ref _运行模式, value);
    }

    public string 系统代理
    {
        get => _系统代理;
        private set => SetProperty(ref _系统代理, value);
    }

    public AsyncRelayCommand 刷新命令 { get; }
    public AsyncRelayCommand 启动命令 { get; }
    public AsyncRelayCommand 停止命令 { get; }
    public AsyncRelayCommand 重启命令 { get; }

    public Task RefreshAsync(CancellationToken cancellationToken) => 刷新Async(cancellationToken);

    private async Task 刷新Async(CancellationToken cancellationToken)
    {
        try
        {
            await _services.Kernel.RefreshStatusAsync(cancellationToken).ConfigureAwait(false);

            var cfgPath = _services.Settings.Current.ActiveConfigPath;
            if (string.IsNullOrWhiteSpace(cfgPath))
                cfgPath = (await _services.Config.EnsureDefaultConfigAsync(cancellationToken).ConfigureAwait(false)).Success
                    ? null
                    : null;

            int? port = null;
            string? mode = null;
            if (!string.IsNullOrWhiteSpace(_services.Settings.Current.ActiveConfigPath))
            {
                var load = await _services.Config.LoadAsync(_services.Settings.Current.ActiveConfigPath!, cancellationToken).ConfigureAwait(false);
                if (load.Doc is not null)
                {
                    port = load.Doc.获取代理端口();
                    mode = load.Doc.获取运行模式();
                }
            }

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                内核状态 = _services.Kernel.状态说明;
                代理端口 = port?.ToString() ?? "-";
                运行模式 = mode switch
                {
                    "global" => "全局",
                    "direct" => "直连",
                    _ => "规则"
                };
                系统代理 = _services.Settings.Current.EnableSystemProxy ? "已开启" : "已关闭";
            });
        }
        catch
        {
        }
    }
}
