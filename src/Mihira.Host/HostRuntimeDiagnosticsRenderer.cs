using System.Text.Json;

namespace Mihira.Host;

internal static class HostRuntimeDiagnosticsRenderer
{
    public static HostRuntimeDiagnosticsDocument BuildDocument(HostRuntimeDiagnosticsSnapshot snapshot)
    {
        return new HostRuntimeDiagnosticsDocument
        {
            Overview = new HostRuntimeDiagnosticsOverview
            {
                Phase = snapshot.State.Phase.ToString(),
                HealthLevel = snapshot.Health.Level.ToString(),
                IsHealthy = snapshot.Health.IsHealthy,
                IsReady = snapshot.Health.IsReady,
                Generation = snapshot.State.Generation,
                Reason = snapshot.State.Reason ?? snapshot.Health.Reason,
            },
            Composition = new HostRuntimeDiagnosticsCompositionSection
            {
                IsConfigDriven = snapshot.Summary.IsConfigDriven,
                RuleTopLevelCount = snapshot.Summary.RuleTopLevelCount,
                RuleSubRuleSetCount = snapshot.Summary.RuleSubRuleSetCount,
                ProtocolOutboundCount = snapshot.Summary.ProtocolOutboundCount,
                ProtocolGroupCount = snapshot.Summary.ProtocolGroupCount,
                ListenerCount = snapshot.Summary.ListenerCount,
            },
            Components = new HostRuntimeDiagnosticsComponentsSection
            {
                RuleEngine = snapshot.Summary.RuleEngineType,
                Dispatcher = snapshot.Summary.DispatcherType,
                ProtocolFactory = snapshot.Summary.ProtocolFactoryType,
                GroupSelector = snapshot.Summary.GroupSelectorType,
                Forwarder = snapshot.Summary.ForwarderType,
                EventSink = snapshot.Summary.EventSinkType,
            },
            Activation = snapshot.Activation is null
                ? null
                : new HostRuntimeDiagnosticsActivationSection
                {
                    Generation = snapshot.Activation.Generation,
                    ActivatedAt = snapshot.Activation.ActivatedAt,
                    LoadedAt = snapshot.Activation.LoadedAt,
                },
            Config = snapshot.Config is null
                ? null
                : new HostRuntimeDiagnosticsConfigSection
                {
                    Path = snapshot.Config.Path,
                    Format = snapshot.Config.Format,
                    LoadedAt = snapshot.Config.LoadedAt,
                },
            HttpRuntime = HostHttpRuntimeContracts.ToDocument(snapshot.HttpRuntime),
        };
    }

    public static string RenderText(HostRuntimeDiagnosticsSnapshot snapshot)
    {
        var document = BuildDocument(snapshot);
        var lines = new List<string>
        {
            $"phase={document.Overview.Phase}; health={document.Overview.HealthLevel}; healthy={document.Overview.IsHealthy}; ready={document.Overview.IsReady}; generation={document.Overview.Generation}",
            $"rules={document.Composition.RuleTopLevelCount}/{document.Composition.RuleSubRuleSetCount}; outbounds={document.Composition.ProtocolOutboundCount}; groups={document.Composition.ProtocolGroupCount}; listeners={document.Composition.ListenerCount}",
            $"components={document.Components.RuleEngine},{document.Components.Dispatcher},{document.Components.ProtocolFactory},{document.Components.GroupSelector},{document.Components.Forwarder},{document.Components.EventSink}",
        };

        if (!string.IsNullOrWhiteSpace(document.Overview.Reason))
        {
            lines.Add($"reason={document.Overview.Reason}");
        }

        if (document.Activation is not null)
        {
            lines.Add($"activation={document.Activation.Generation}; activatedAt={document.Activation.ActivatedAt:O}; loadedAt={document.Activation.LoadedAt?.ToString("O")}");
        }

        if (document.Config is not null)
        {
            lines.Add($"config={document.Config.Path}; format={document.Config.Format}; loadedAt={document.Config.LoadedAt?.ToString("O")}");
        }

        if (document.HttpRuntime is not null)
        {
            lines.Add($"httpRuntime={document.HttpRuntime.Phase}; acceptor={document.HttpRuntime.Acceptor}; listener={document.HttpRuntime.Listener}; draining={document.HttpRuntime.IsDraining}; lastError={document.HttpRuntime.LastError}; restartCount={document.HttpRuntime.RestartCount}; lastRestartSucceeded={document.HttpRuntime.LastRestartSucceeded}; lastRestartMessage={document.HttpRuntime.LastRestartMessage}; lastBindingMutationSucceeded={document.HttpRuntime.LastBindingMutationSucceeded}; lastBindingMutationRolledBack={document.HttpRuntime.LastBindingMutationRolledBack}; lastBindingMutationMessage={document.HttpRuntime.LastBindingMutationMessage}");
        }

        return string.Join(Environment.NewLine, lines);
    }

    public static string RenderJson(HostRuntimeDiagnosticsSnapshot snapshot)
    {
        var document = BuildDocument(snapshot);
        return JsonSerializer.Serialize(document, new JsonSerializerOptions
        {
            WriteIndented = true,
        });
    }
}

internal sealed class HostRuntimeDiagnosticsDocument
{
    public required HostRuntimeDiagnosticsOverview Overview { get; init; }
    public required HostRuntimeDiagnosticsCompositionSection Composition { get; init; }
    public required HostRuntimeDiagnosticsComponentsSection Components { get; init; }
    public HostRuntimeDiagnosticsActivationSection? Activation { get; init; }
    public HostRuntimeDiagnosticsConfigSection? Config { get; init; }
    public HostRuntimeHttpRuntimeDocument? HttpRuntime { get; init; }
}

internal sealed class HostRuntimeDiagnosticsOverview
{
    public required string Phase { get; init; }
    public required string HealthLevel { get; init; }
    public required bool IsHealthy { get; init; }
    public required bool IsReady { get; init; }
    public required long Generation { get; init; }
    public string? Reason { get; init; }
}

internal sealed class HostRuntimeDiagnosticsCompositionSection
{
    public required bool IsConfigDriven { get; init; }
    public required int RuleTopLevelCount { get; init; }
    public required int RuleSubRuleSetCount { get; init; }
    public required int ProtocolOutboundCount { get; init; }
    public required int ProtocolGroupCount { get; init; }
    public required int ListenerCount { get; init; }
}

internal sealed class HostRuntimeDiagnosticsComponentsSection
{
    public required string RuleEngine { get; init; }
    public required string Dispatcher { get; init; }
    public required string ProtocolFactory { get; init; }
    public required string GroupSelector { get; init; }
    public required string Forwarder { get; init; }
    public required string EventSink { get; init; }
}

internal sealed class HostRuntimeDiagnosticsActivationSection
{
    public required long Generation { get; init; }
    public required DateTimeOffset ActivatedAt { get; init; }
    public DateTimeOffset? LoadedAt { get; init; }
}

internal sealed class HostRuntimeDiagnosticsConfigSection
{
    public string? Path { get; init; }
    public string? Format { get; init; }
    public DateTimeOffset? LoadedAt { get; init; }
}
