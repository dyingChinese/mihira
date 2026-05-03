using Mihira.Infrastructure.Abstractions;

namespace Mihira.Core.Services;

public sealed class SystemIntegrationService
{
    private readonly ISystemProxyService _proxy;
    private readonly IAutoStartService _autoStart;

    public SystemIntegrationService(ISystemProxyService proxy, IAutoStartService autoStart)
    {
        _proxy = proxy;
        _autoStart = autoStart;
    }

    public bool 系统代理可用 => _proxy.IsSupported;
    public bool 开机自启可用 => _autoStart.IsSupported;

    public async Task<(bool Success, string Message)> 设置系统代理Async(bool enabled, string proxyServer, CancellationToken cancellationToken)
    {
        var r = await _proxy.SetEnabledAsync(enabled, proxyServer, cancellationToken).ConfigureAwait(false);
        return (r.Success, r.Message);
    }

    public async Task<(bool Success, string Message)> 设置开机自启Async(bool enabled, string appExecutablePath, CancellationToken cancellationToken)
    {
        var r = await _autoStart.SetEnabledAsync(enabled, appExecutablePath, cancellationToken).ConfigureAwait(false);
        return (r.Success, r.Message);
    }
}

