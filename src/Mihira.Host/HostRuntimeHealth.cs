namespace Mihira.Host;

internal enum HostRuntimeHealthLevel
{
    Unknown,
    Healthy,
    Degraded,
    Unhealthy,
}

internal sealed class HostRuntimeHealthSnapshot
{
    public required HostRuntimeHealthLevel Level { get; init; }
    public required bool IsHealthy { get; init; }
    public required bool IsReady { get; init; }
    public required HostRuntimePhase Phase { get; init; }
    public required long Generation { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
    public string? Reason { get; init; }
}

