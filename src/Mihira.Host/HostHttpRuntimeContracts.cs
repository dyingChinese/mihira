namespace Mihira.Host;

internal sealed class HostRuntimeHttpRuntimeDocument
{
    public required string Phase { get; init; }
    public required string Acceptor { get; init; }
    public required string Listener { get; init; }
    public string? LastError { get; init; }
    public required bool IsDraining { get; init; }
    public required long RestartCount { get; init; }
    public DateTimeOffset? LastRestartAttemptedAt { get; init; }
    public DateTimeOffset? LastRestartCompletedAt { get; init; }
    public bool? LastRestartSucceeded { get; init; }
    public string? LastRestartMessage { get; init; }
    public DateTimeOffset? LastBindingMutationAttemptedAt { get; init; }
    public DateTimeOffset? LastBindingMutationCompletedAt { get; init; }
    public bool? LastBindingMutationSucceeded { get; init; }
    public required bool LastBindingMutationRolledBack { get; init; }
    public string? LastBindingMutationMessage { get; init; }
}

internal static class HostHttpRuntimeContracts
{
    public static HostRuntimeHttpRuntimeDocument? ToDocument(HostHttpRuntimeStatusSnapshot? status)
    {
        return status is null
            ? null
            : new HostRuntimeHttpRuntimeDocument
            {
                Phase = status.Phase.ToString(),
                Acceptor = status.AcceptorName,
                Listener = status.ListenerName,
                LastError = status.LastError,
                IsDraining = status.IsDraining,
                RestartCount = status.RestartCount,
                LastRestartAttemptedAt = status.LastRestartAttemptedAt,
                LastRestartCompletedAt = status.LastRestartCompletedAt,
                LastRestartSucceeded = status.LastRestartSucceeded,
                LastRestartMessage = status.LastRestartMessage,
                LastBindingMutationAttemptedAt = status.LastBindingMutationAttemptedAt,
                LastBindingMutationCompletedAt = status.LastBindingMutationCompletedAt,
                LastBindingMutationSucceeded = status.LastBindingMutationSucceeded,
                LastBindingMutationRolledBack = status.LastBindingMutationRolledBack,
                LastBindingMutationMessage = status.LastBindingMutationMessage,
            };
    }
}

