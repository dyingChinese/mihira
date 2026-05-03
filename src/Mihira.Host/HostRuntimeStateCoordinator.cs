using Mihira.Core.Logging;

namespace Mihira.Host;

internal enum HostRuntimePhase
{
    Created,
    Initializing,
    Starting,
    Running,
    Switching,
    Stopping,
    Stopped,
    Faulted,
}

internal sealed class HostRuntimeStateCoordinator
{
    private readonly object _gate = new();
    private readonly IMihiraLogger _logger;

    public HostRuntimeStateCoordinator(HostRuntimeComposition composition, IMihiraLogger logger)
        : this(CreateInitialState(composition), logger)
    {
    }

    public HostRuntimeStateCoordinator(HostRuntimeActivation activation, IMihiraLogger logger)
        : this(CreateState(HostRuntimePhase.Created, activation.Generation, activation.Summary, null), logger)
    {
    }

    private HostRuntimeStateCoordinator(HostRuntimeStateSnapshot initialState, IMihiraLogger logger)
    {
        _logger = logger;
        Current = initialState;
    }

    public HostRuntimeStateSnapshot Current { get; private set; }

    public HostRuntimeStateSnapshot TransitionTo(
        HostRuntimePhase phase,
        HostRuntimeComposition composition,
        string? reason = null)
        => TransitionTo(phase, generation: 0, HostRuntimeDiagnostics.CreateSummary(composition), reason);

    public HostRuntimeStateSnapshot TransitionTo(
        HostRuntimePhase phase,
        HostRuntimeActivation activation,
        string? reason = null)
        => TransitionTo(phase, activation.Generation, activation.Summary, reason);

    public HostRuntimeStateSnapshot TransitionTo(
        HostRuntimePhase phase,
        long generation,
        HostRuntimeSummary summary,
        string? reason = null)
    {
        lock (_gate)
        {
            Current = CreateState(phase, generation, summary, reason);
            _logger.Information("Host runtime phase changed.", new Dictionary<string, object?>(HostRuntimeDiagnostics.ToLogFields(Current), StringComparer.OrdinalIgnoreCase));
            return Current;
        }
    }

    private static HostRuntimeStateSnapshot CreateInitialState(HostRuntimeComposition composition)
        => CreateState(HostRuntimePhase.Created, 0, HostRuntimeDiagnostics.CreateSummary(composition), null);

    private static HostRuntimeStateSnapshot CreateState(
        HostRuntimePhase phase,
        long generation,
        HostRuntimeSummary summary,
        string? reason)
    {
        return new HostRuntimeStateSnapshot
        {
            Phase = phase,
            Generation = generation,
            UpdatedAt = DateTimeOffset.UtcNow,
            Reason = reason,
            Summary = summary,
        };
    }
}

internal sealed class HostRuntimeStateSnapshot
{
    public required HostRuntimePhase Phase { get; init; }
    public required long Generation { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
    public string? Reason { get; init; }
    public required HostRuntimeSummary Summary { get; init; }
}

