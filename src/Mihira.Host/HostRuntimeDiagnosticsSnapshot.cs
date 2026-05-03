namespace Mihira.Host;

internal sealed class HostRuntimeDiagnosticsSnapshot
{
    public required HostRuntimeSummary Summary { get; init; }
    public required HostRuntimeStateSnapshot State { get; init; }
    public required HostRuntimeHealthSnapshot Health { get; init; }
    public HostRuntimeActivation? Activation { get; init; }
    public HostRuntimeConfigMetadataSnapshot? Config { get; init; }
    public HostHttpRuntimeStatusSnapshot? HttpRuntime { get; init; }
}

internal sealed class HostRuntimeConfigMetadataSnapshot
{
    public string? Path { get; init; }
    public string? Format { get; init; }
    public DateTimeOffset? LoadedAt { get; init; }
}
