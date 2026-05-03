using Mihira.Infrastructure.Primitives;

namespace Mihira.Infrastructure.Abstractions;

public interface IAutoStartService
{
    bool IsSupported { get; }
    Task<OperationResult> SetEnabledAsync(bool enabled, string appExecutablePath, CancellationToken cancellationToken);
}

