using Mihira.Infrastructure.Primitives;

namespace Mihira.Infrastructure.Abstractions;

public interface ISystemProxyService
{
    bool IsSupported { get; }
    Task<OperationResult> SetEnabledAsync(bool enabled, string proxyServer, CancellationToken cancellationToken);
}

