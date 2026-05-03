using Mihira.Core.Observability;

namespace Mihira.Host;

/// <summary>
/// Host 运行时诊断与装配摘要。
/// </summary>
internal static class HostRuntimeDiagnostics
{
    public static HostRuntimeSummary CreateSummary(HostRuntimeComposition composition)
    {
        return new HostRuntimeSummary
        {
            IsConfigDriven = composition.Config is not null,
            RuleTopLevelCount = composition.RuleWrapperCatalog.TopLevelRules.Count,
            RuleSubRuleSetCount = composition.RuleWrapperCatalog.SubRules.Count,
            ProtocolOutboundCount = composition.ProtocolCatalog.Outbounds.Count,
            ProtocolGroupCount = composition.ProtocolCatalog.Groups.Count,
            ListenerCount = composition.NetworkCatalog?.Listeners.Definitions.Count ?? 0,
            RuleEngineType = composition.RuleEngine.GetType().Name,
            DispatcherType = composition.RuleDrivenDispatcher.GetType().Name,
            ProtocolFactoryType = composition.ProtocolFactory.GetType().Name,
            GroupSelectorType = composition.GroupSelector.GetType().Name,
            ForwarderType = composition.Forwarder.GetType().Name,
            EventSinkType = composition.EventSink.GetType().Name,
        };
    }

    public static IReadOnlyDictionary<string, object?> ToLogFields(HostRuntimeSummary summary)
    {
        return new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["isConfigDriven"] = summary.IsConfigDriven,
            ["ruleTopLevelCount"] = summary.RuleTopLevelCount,
            ["ruleSubRuleSetCount"] = summary.RuleSubRuleSetCount,
            ["protocolOutboundCount"] = summary.ProtocolOutboundCount,
            ["protocolGroupCount"] = summary.ProtocolGroupCount,
            ["listenerCount"] = summary.ListenerCount,
            ["ruleEngine"] = summary.RuleEngineType,
            ["dispatcher"] = summary.DispatcherType,
            ["protocolFactory"] = summary.ProtocolFactoryType,
            ["groupSelector"] = summary.GroupSelectorType,
            ["forwarder"] = summary.ForwarderType,
            ["eventSink"] = summary.EventSinkType,
            [RuntimeEventAttributeKeys.TraceId] = null,
        };
    }

    public static IReadOnlyDictionary<string, object?> ToLogFields(HostRuntimeStateSnapshot state)
    {
        return new Dictionary<string, object?>(ToLogFields(state.Summary), StringComparer.OrdinalIgnoreCase)
        {
            ["runtimePhase"] = state.Phase.ToString(),
            ["runtimeGeneration"] = state.Generation,
            ["runtimeUpdatedAt"] = state.UpdatedAt,
            ["runtimeReason"] = state.Reason,
        };
    }

    public static HostRuntimeHealthSnapshot CreateHealth(
        HostRuntimeStateSnapshot state,
        HostHttpRuntimeStatusSnapshot? httpRuntimeStatus = null)
    {
        var (level, healthy, ready, reason) = state.Phase switch
        {
            HostRuntimePhase.Running => (HostRuntimeHealthLevel.Healthy, true, true, state.Reason),
            HostRuntimePhase.Switching => (HostRuntimeHealthLevel.Degraded, true, false, state.Reason ?? "runtime-switching"),
            HostRuntimePhase.Initializing or HostRuntimePhase.Starting => (HostRuntimeHealthLevel.Degraded, true, false, state.Reason ?? "runtime-starting"),
            HostRuntimePhase.Stopping => (HostRuntimeHealthLevel.Degraded, false, false, state.Reason ?? "runtime-stopping"),
            HostRuntimePhase.Stopped or HostRuntimePhase.Faulted => (HostRuntimeHealthLevel.Unhealthy, false, false, state.Reason ?? "runtime-unavailable"),
            HostRuntimePhase.Created => (HostRuntimeHealthLevel.Unknown, false, false, state.Reason ?? "runtime-created"),
            _ => (HostRuntimeHealthLevel.Unknown, false, false, state.Reason),
        };

        if (httpRuntimeStatus is not null)
        {
            (level, healthy, ready, reason) = ApplyHttpRuntimeHealthCoupling(
                level,
                healthy,
                ready,
                reason,
                httpRuntimeStatus);
        }

        return new HostRuntimeHealthSnapshot
        {
            Level = level,
            IsHealthy = healthy,
            IsReady = ready,
            Phase = state.Phase,
            Generation = state.Generation,
            UpdatedAt = state.UpdatedAt,
            Reason = reason,
        };
    }

    private static (HostRuntimeHealthLevel level, bool healthy, bool ready, string? reason) ApplyHttpRuntimeHealthCoupling(
        HostRuntimeHealthLevel baseLevel,
        bool baseHealthy,
        bool baseReady,
        string? baseReason,
        HostHttpRuntimeStatusSnapshot httpRuntimeStatus)
    {
        return httpRuntimeStatus.Phase switch
        {
            HostHttpRuntimePhase.Running when !httpRuntimeStatus.IsDraining
                => (baseLevel, baseHealthy, baseReady, baseReason),

            HostHttpRuntimePhase.Created or HostHttpRuntimePhase.Starting
                => (
                    MaxLevel(baseLevel, HostRuntimeHealthLevel.Degraded),
                    baseHealthy,
                    false,
                    CombineReason(baseReason, DescribeStartingReason(httpRuntimeStatus))),

            HostHttpRuntimePhase.Restarting
                => (
                    MaxLevel(baseLevel, HostRuntimeHealthLevel.Degraded),
                    baseHealthy,
                    false,
                    CombineReason(baseReason, DescribeRestartingReason(httpRuntimeStatus))),

            HostHttpRuntimePhase.Stopping or HostHttpRuntimePhase.Running when httpRuntimeStatus.IsDraining
                => (
                    MaxLevel(baseLevel, HostRuntimeHealthLevel.Degraded),
                    baseHealthy,
                    false,
                    CombineReason(baseReason, "http-runtime-draining")),

            HostHttpRuntimePhase.Faulted or HostHttpRuntimePhase.Stopped
                => (
                    HostRuntimeHealthLevel.Unhealthy,
                    false,
                    false,
                    CombineReason(baseReason, DescribeFailureReason(httpRuntimeStatus))),

            _ => (baseLevel, baseHealthy, baseReady, baseReason),
        };
    }

    private static string DescribeStartingReason(HostHttpRuntimeStatusSnapshot status)
    {
        if (IsBindingMutationPending(status))
        {
            return "http-runtime-binding-updating";
        }

        return "http-runtime-starting";
    }

    private static string DescribeRestartingReason(HostHttpRuntimeStatusSnapshot status)
    {
        if (IsBindingMutationPending(status))
        {
            return "http-runtime-binding-updating";
        }

        return "http-runtime-restarting";
    }

    private static string DescribeFailureReason(HostHttpRuntimeStatusSnapshot status)
    {
        if (status.LastBindingMutationSucceeded == false
            && !string.IsNullOrWhiteSpace(status.LastBindingMutationMessage))
        {
            return status.LastBindingMutationMessage;
        }

        if (status.LastRestartSucceeded == false
            && !string.IsNullOrWhiteSpace(status.LastRestartMessage))
        {
            return status.LastRestartMessage;
        }

        return status.LastError ?? "http-runtime-unavailable";
    }

    private static bool IsBindingMutationPending(HostHttpRuntimeStatusSnapshot status)
    {
        return status.LastBindingMutationSucceeded is null
               && status.LastBindingMutationAttemptedAt is not null
               && string.Equals(
                   status.LastBindingMutationMessage,
                   "HTTP runtime binding update requested.",
                   StringComparison.Ordinal);
    }

    private static HostRuntimeHealthLevel MaxLevel(HostRuntimeHealthLevel left, HostRuntimeHealthLevel right)
    {
        return Rank(left) >= Rank(right) ? left : right;

        static int Rank(HostRuntimeHealthLevel level) => level switch
        {
            HostRuntimeHealthLevel.Unknown => 0,
            HostRuntimeHealthLevel.Healthy => 1,
            HostRuntimeHealthLevel.Degraded => 2,
            HostRuntimeHealthLevel.Unhealthy => 3,
            _ => 0,
        };
    }

    private static string? CombineReason(string? runtimeReason, string? httpReason)
    {
        if (string.IsNullOrWhiteSpace(runtimeReason))
        {
            return httpReason;
        }

        if (string.IsNullOrWhiteSpace(httpReason))
        {
            return runtimeReason;
        }

        return $"{runtimeReason}; {httpReason}";
    }

    public static IReadOnlyDictionary<string, object?> ToLogFields(HostRuntimeHealthSnapshot health)
    {
        return new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["healthLevel"] = health.Level.ToString(),
            ["isHealthy"] = health.IsHealthy,
            ["isReady"] = health.IsReady,
            ["runtimePhase"] = health.Phase.ToString(),
            ["runtimeGeneration"] = health.Generation,
            ["runtimeUpdatedAt"] = health.UpdatedAt,
            ["healthReason"] = health.Reason,
        };
    }

    public static HostRuntimeDiagnosticsSnapshot CreateSnapshot(
        HostRuntimeComposition composition,
        HostRuntimeStateSnapshot state,
        HostRuntimeActivation? activation = null,
        HostLoadedConfig? loadedConfig = null,
        HostHttpRuntimeStatusSnapshot? httpRuntimeStatus = null)
    {
        var summary = activation?.Summary ?? CreateSummary(composition);
        return new HostRuntimeDiagnosticsSnapshot
        {
            Summary = summary,
            State = state,
            Health = CreateHealth(state, httpRuntimeStatus),
            Activation = activation,
            Config = loadedConfig is null
                ? null
                : new HostRuntimeConfigMetadataSnapshot
                {
                    Path = loadedConfig.Path,
                    Format = loadedConfig.Snapshot.Format,
                    LoadedAt = loadedConfig.Snapshot.LoadedAt,
                },
            HttpRuntime = httpRuntimeStatus,
        };
    }

    public static IReadOnlyDictionary<string, object?> ToLogFields(HostHttpRuntimeStatusSnapshot status)
    {
        return new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["httpRuntimePhase"] = status.Phase.ToString(),
            ["httpRuntimeAcceptor"] = status.AcceptorName,
            ["httpRuntimeListener"] = status.ListenerName,
            ["httpRuntimeLastError"] = status.LastError,
            ["httpRuntimeIsDraining"] = status.IsDraining,
            ["httpRuntimeRestartCount"] = status.RestartCount,
            ["httpRuntimeLastRestartAttemptedAt"] = status.LastRestartAttemptedAt,
            ["httpRuntimeLastRestartCompletedAt"] = status.LastRestartCompletedAt,
            ["httpRuntimeLastRestartSucceeded"] = status.LastRestartSucceeded,
            ["httpRuntimeLastRestartMessage"] = status.LastRestartMessage,
            ["httpRuntimeLastBindingMutationAttemptedAt"] = status.LastBindingMutationAttemptedAt,
            ["httpRuntimeLastBindingMutationCompletedAt"] = status.LastBindingMutationCompletedAt,
            ["httpRuntimeLastBindingMutationSucceeded"] = status.LastBindingMutationSucceeded,
            ["httpRuntimeLastBindingMutationRolledBack"] = status.LastBindingMutationRolledBack,
            ["httpRuntimeLastBindingMutationMessage"] = status.LastBindingMutationMessage,
        };
    }

    public static IReadOnlyDictionary<string, object?> ToLogFields(HostRuntimeDiagnosticsSnapshot snapshot)
    {
        var result = new Dictionary<string, object?>(ToLogFields(snapshot.State), StringComparer.OrdinalIgnoreCase);

        foreach (var (key, value) in ToLogFields(snapshot.Health))
        {
            result[key] = value;
        }

        if (snapshot.Activation is not null)
        {
            result["activationGeneration"] = snapshot.Activation.Generation;
            result["activationActivatedAt"] = snapshot.Activation.ActivatedAt;
            result["activationLoadedAt"] = snapshot.Activation.LoadedAt;
        }

        if (snapshot.Config is not null)
        {
            result["configPath"] = snapshot.Config.Path;
            result["configFormat"] = snapshot.Config.Format;
            result["configLoadedAt"] = snapshot.Config.LoadedAt;
        }

        if (snapshot.HttpRuntime is not null)
        {
            foreach (var (key, value) in ToLogFields(snapshot.HttpRuntime))
            {
                result[key] = value;
            }
        }

        return result;
    }
}

internal sealed class HostRuntimeSummary
{
    public required bool IsConfigDriven { get; init; }
    public required int RuleTopLevelCount { get; init; }
    public required int RuleSubRuleSetCount { get; init; }
    public required int ProtocolOutboundCount { get; init; }
    public required int ProtocolGroupCount { get; init; }
    public required int ListenerCount { get; init; }
    public required string RuleEngineType { get; init; }
    public required string DispatcherType { get; init; }
    public required string ProtocolFactoryType { get; init; }
    public required string GroupSelectorType { get; init; }
    public required string ForwarderType { get; init; }
    public required string EventSinkType { get; init; }
}
