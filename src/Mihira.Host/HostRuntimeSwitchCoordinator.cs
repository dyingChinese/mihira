using Mihira.Core.Logging;

namespace Mihira.Host;

/// <summary>
/// Host 运行中 composition 切换边界骨架。
/// </summary>
internal sealed class HostRuntimeSwitchCoordinator
{
    private readonly object _gate = new();
    private readonly IMihiraLogger _logger;

    public HostRuntimeSwitchCoordinator(HostRuntimeComposition initialComposition, IMihiraLogger logger)
    {
        _logger = logger;
        Current = CreateActivation(initialComposition, generation: 0);
    }

    public HostRuntimeActivation Current { get; private set; }

    public HostRuntimeActivation PrepareNext(HostRuntimeComposition composition)
    {
        lock (_gate)
        {
            return CreateActivation(composition, Current.Generation + 1);
        }
    }

    public HostRuntimeSwitchResult Commit(HostRuntimeActivation next)
    {
        lock (_gate)
        {
            var previous = Current;
            Current = next;

            var result = new HostRuntimeSwitchResult
            {
                Previous = previous,
                Current = next,
            };

            _logger.Information("Host runtime activation switched.", new Dictionary<string, object?>(HostRuntimeDiagnostics.ToLogFields(next.Summary), StringComparer.OrdinalIgnoreCase)
            {
                ["previousGeneration"] = previous.Generation,
                ["currentGeneration"] = next.Generation,
                ["previousConfigLoadedAt"] = previous.LoadedAt,
                ["currentConfigLoadedAt"] = next.LoadedAt,
            });

            return result;
        }
    }

    private static HostRuntimeActivation CreateActivation(HostRuntimeComposition composition, long generation)
    {
        return new HostRuntimeActivation
        {
            Generation = generation,
            ActivatedAt = DateTimeOffset.UtcNow,
            LoadedAt = composition.Config is null ? null : DateTimeOffset.UtcNow,
            Composition = composition,
            Summary = HostRuntimeDiagnostics.CreateSummary(composition),
        };
    }
}

internal sealed class HostRuntimeActivation
{
    public required long Generation { get; init; }
    public required DateTimeOffset ActivatedAt { get; init; }
    public required DateTimeOffset? LoadedAt { get; init; }
    public required HostRuntimeComposition Composition { get; init; }
    public required HostRuntimeSummary Summary { get; init; }
}

internal sealed class HostRuntimeSwitchResult
{
    public required HostRuntimeActivation Previous { get; init; }
    public required HostRuntimeActivation Current { get; init; }
}

