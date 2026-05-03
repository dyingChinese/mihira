using Mihira.Config.Models.Runtime;
using Mihira.Core.Logging;
using Mihira.Core.Observability;
using Mihira.Network.Building;
using Mihira.Network.Runtime;
using Mihira.Protocols.Abstractions;
using Mihira.Protocols.Building;
using Mihira.Protocols.Models;
using Mihira.Protocols.Runtime;
using Mihira.Rules.Abstractions;
using Mihira.Rules.Models;
using Mihira.Rules.Parsing;
using Mihira.Rules.Runtime;

namespace Mihira.Host;

/// <summary>
/// Host 最小运行时装配骨架。
/// </summary>
internal static class HostRuntimeBootstrap
{
    public static HostRuntimeComposition CreateDefault(IMihiraLogger logger)
    {
        return CreateFromCatalogs(
            logger,
            config: null,
            ruleCatalog: null,
            wrapperCatalog: CreateDefaultRuleCatalog(),
            networkCatalog: null,
            protocolCatalog: CreateDefaultProtocolCatalog());
    }

    public static HostRuntimeComposition CreateFromConfig(MihomoConfigModel config, IMihiraLogger logger)
    {
        var ruleCatalog = MihomoRuleRuntimeCatalogBuilder.Build(config.Rules);
        var wrapperCatalog = RuleWrapperCatalogBuilder.Build(ruleCatalog);
        var networkCatalog = MihomoNetworkRuntimeCatalogBuilder.Build(config, ruleCatalog, wrapperCatalog);
        var protocolCatalog = MihomoProtocolRuntimeCatalogBuilder.Build(
            config, 
            networkCatalog.Dispatch.ExecutionPlan.SupportsDnsDialer,
            networkCatalog.Dispatch.ExecutionPlan.UsesNatTable);

        return CreateFromCatalogs(
            logger,
            config,
            ruleCatalog,
            wrapperCatalog,
            networkCatalog,
            protocolCatalog);
    }

    private static RuleWrapperCatalog CreateDefaultRuleCatalog()
    {
        return new RuleWrapperCatalog
        {
            SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new RuleWrapperState(new AtomicRuleNode
                {
                    Kind = RuleKind.Match,
                    Adapter = "DIRECT",
                    Payload = string.Empty,
                    OriginalText = "MATCH,DIRECT",
                    Parameters = [],
                    ProviderNames = [],
                    Semantics = new AtomicRuleSemantics
                    {
                        IsSourceScope = false,
                        NoResolveIp = false,
                        RequiresResolveIp = false,
                        RequiresProcessLookup = false,
                        RequiresGeoData = false,
                        RequiresMmdb = false,
                        IsRegexPayload = false,
                        IsWildcardPayload = false,
                        IsRangePayload = false,
                        NormalizedPayload = string.Empty,
                        DependencyKeys = [],
                    },
                }),
            ],
        };
    }

    private static ProtocolRuntimeCatalog CreateDefaultProtocolCatalog()
    {
        return new ProtocolRuntimeCatalog
        {
            Outbounds = new Dictionary<string, OutboundProtocolNode>(StringComparer.OrdinalIgnoreCase)
            {
                ["DIRECT"] = new BuiltinProtocolNode
                {
                    Name = "DIRECT",
                    Kind = "direct",
                    IsBuiltin = true,
                    IsProxyGroup = false,
                    DialerProxy = null,
                    Descriptor = new ProtocolDescriptor("direct", new Dictionary<string, string>()),
                    InstantiationPlan = new ProtocolInstantiationPlan
                    {
                        CanInstantiateDirectly = false,
                        RequiresFactory = false,
                        RequiresDialerProxyChain = false,
                        IsTerminalBuiltin = true,
                        FactoryOptions = new Dictionary<string, string>(),
                    },
                    Behavior = BuiltinProtocolBehavior.Direct,
                },
            },
            Groups = new Dictionary<string, ProtocolGroupNode>(StringComparer.OrdinalIgnoreCase),
            SelectionPlan = new ProtocolSelectionPlan
            {
                SupportsBuiltinOutbounds = true,
                SupportsProxyGroups = true,
                SupportsDialerProxyChain = true,
                UsesProtocolDescriptorBridge = true,
            },
            ExecutionPlan = new ProtocolExecutionPlan
            {
                SupportsConnectContextBridge = true,
                SupportsClientServerStreamPairing = true,
                SupportsForwardingPipeline = true,
                SupportsConnectResult = true,
                SupportsBidirectionalRelay = true,
            },
        };
    }

    private static HostRuntimeComposition CreateFromCatalogs(
        IMihiraLogger logger,
        MihomoConfigModel? config,
        RuleRuntimeCatalog? ruleCatalog,
        RuleWrapperCatalog wrapperCatalog,
        Network.Models.NetworkRuntimeCatalog? networkCatalog,
        ProtocolRuntimeCatalog protocolCatalog)
    {
        var eventSink = new LoggerRuntimeEventSink(logger);
        var ruleEngine = new DefaultRuleEngine(wrapperCatalog, eventSink);
        var protocolFactory = new DefaultProtocolFactory();
        var groupStateStore = new InMemoryProtocolGroupStateStore();
        var groupSelector = new DefaultProtocolGroupSelector(groupStateStore, eventSink);
        var forwarder = new BidirectionalStreamForwarder(eventSink);
        var dispatcher = new DefaultNetworkDispatcher(
            protocolCatalog,
            protocolFactory,
            forwarder,
            logger,
            groupSelector,
            eventSink);
        var ruleDrivenDispatcher = new RuleDrivenNetworkDispatcher(ruleEngine, dispatcher, eventSink);

        return new HostRuntimeComposition
        {
            Logger = logger,
            EventSink = eventSink,
            Config = config,
            RuleCatalog = ruleCatalog,
            RuleWrapperCatalog = wrapperCatalog,
            NetworkCatalog = networkCatalog,
            ProtocolCatalog = protocolCatalog,
            RuleEngine = ruleEngine,
            ProtocolFactory = protocolFactory,
            GroupStateStore = groupStateStore,
            GroupSelector = groupSelector,
            Forwarder = forwarder,
            Dispatcher = dispatcher,
            RuleDrivenDispatcher = ruleDrivenDispatcher,
        };
    }
}

internal sealed class HostRuntimeComposition
{
    public required IMihiraLogger Logger { get; init; }
    public required IRuntimeEventSink EventSink { get; init; }
    public MihomoConfigModel? Config { get; init; }
    public RuleRuntimeCatalog? RuleCatalog { get; init; }
    public required RuleWrapperCatalog RuleWrapperCatalog { get; init; }
    public Network.Models.NetworkRuntimeCatalog? NetworkCatalog { get; init; }
    public required ProtocolRuntimeCatalog ProtocolCatalog { get; init; }
    public required IRuleEngine RuleEngine { get; init; }
    public required IProtocolFactory ProtocolFactory { get; init; }
    public required IProtocolGroupStateStore GroupStateStore { get; init; }
    public required IProtocolGroupSelector GroupSelector { get; init; }
    public required IProtocolForwarder Forwarder { get; init; }
    public required DefaultNetworkDispatcher Dispatcher { get; init; }
    public required RuleDrivenNetworkDispatcher RuleDrivenDispatcher { get; init; }
}
