using Mihira.Config.Models.Runtime;
using Mihira.Network.Models;
using Mihira.Rules.Models;
using Mihira.Rules.Runtime;

namespace Mihira.Network.Building;

/// <summary>
/// 将 `Config` + `Rules` 目录转换为 Network 可消费的运行时目录。
/// <para>
/// 当前阶段聚焦 tunnel/listener/dispatch 的输入建模，不执行真实网络逻辑。
/// </para>
/// </summary>
public static class MihomoNetworkRuntimeCatalogBuilder
{
    public static NetworkRuntimeCatalog Build(
        MihomoConfigModel config,
        RuleRuntimeCatalog rules,
        RuleWrapperCatalog wrappers)
    {
        return new NetworkRuntimeCatalog
        {
            Listeners = new ListenerRuntimeCatalog
            {
                Definitions = config.Listeners.Definitions.ToDictionary(
                    pair => pair.Key,
                    pair => new ListenerRuntimeNode
                    {
                        Name = pair.Value.Name,
                        Type = pair.Value.Type,
                        Listen = pair.Value.Listen,
                        RawMapping = pair.Value.RawMapping,
                    },
                    StringComparer.OrdinalIgnoreCase),
                State = new ListenerRuntimeState
                {
                    ActiveListenerCount = config.Listeners.Definitions.Count,
                    CurrentBindAddress = config.General.Inbound.BindAddress,
                    CurrentAllowLan = config.General.Inbound.AllowLan,
                    ReloadGeneration = 0,
                    RecreateGeneration = 0,
                    LastReloadAt = null,
                    LastRecreateAt = null,
                },
                RecreatePlan = new ListenerRecreatePlan
                {
                    AllowLan = config.General.Inbound.AllowLan,
                    BindAddress = config.General.Inbound.BindAddress,
                    RecreateOrder =
                    [
                        "HTTP",
                        "SOCKS",
                        "REDIR",
                        "TPROXY",
                        "MIXED",
                        "SHADOWSOCKS",
                        "VMESS",
                        "TUIC",
                        "TUN",
                    ],
                },
                InboundListen = new InboundListenPlan
                {
                    SupportsTfo = true,
                    SupportsMptcp = true,
                    UsesPreResolveValidation = true,
                    SupportsTcpListen = true,
                    SupportsPacketListen = true,
                    RewritesLocalhostBeforeListen = true,
                    RejectsNonIpHostAtListenStage = true,
                },
                TunnelListener = new TunnelListenerPlan
                {
                    SupportsTcpTunnelListener = true,
                    SupportsUdpTunnelListener = true,
                    ValidatesTargetAddress = true,
                    InjectsSpecialProxyAddition = true,
                    WrapsSocketAsInboundContext = true,
                    WrapsPacketAsInboundContext = true,
                    UsesBackgroundAcceptLoop = true,
                    UsesBackgroundReadLoop = true,
                },
            },
            Tunnel = new TunnelRuntimeCatalog
            {
                TopLevelRules = wrappers.TopLevelRules,
                SubRules = wrappers.SubRules,
                RuleProviders = rules.Providers.Providers,
                Proxies = config.Proxies.Definitions,
                ProxyProviders = config.Proxies.Providers,
                Status = TunnelStatusRuntime.Running,
                Mode = ParseMode(config.General.Mode),
                State = new TunnelRuntimeState
                {
                    CurrentStatus = TunnelStatusRuntime.Running,
                    CurrentMode = ParseMode(config.General.Mode),
                    ReloadGeneration = 0,
                    RuleHotSwapCount = 0,
                    ProxyHotSwapCount = 0,
                    ListenerHotSwapCount = 0,
                    LastReloadAt = null,
                    LastRuleHotSwapAt = null,
                    LastProxyHotSwapAt = null,
                    LastListenerHotSwapAt = null,
                },
                UpdatePlan = new TunnelUpdatePlan
                {
                    SupportsRuleHotSwap = true,
                    SupportsProxyHotSwap = true,
                    SupportsListenerHotSwap = true,
                    UsesRuleUpdateCallback = true,
                },
                QueuePlan = new TunnelQueuePlan
                {
                    TcpQueueCapacity = 64,
                    UdpQueueCapacity = 64,
                    UdpWorkerCount = 4,
                    UsesLazyTcpQueueInit = true,
                    UsesLazyUdpQueueInit = true,
                    UsesHashedUdpWorkerDispatch = true,
                },
                CallbackPlan = new TunnelCallbackPlan
                {
                    HasRuleUpdateCallback = true,
                    EmitsProviderUpdates = true,
                    UsesConfigMutex = true,
                },
                IngressPlan = new TunnelIngressPlan
                {
                    SupportsTcpIngress = true,
                    SupportsUdpIngress = true,
                    WrapsInboundContext = true,
                },
            },
            Dispatch = new DispatchRuntimeCatalog
            {
                SniffingEnabled = config.Sniffer.Enable,
                DnsEnabled = config.Dns.Enable,
                Mode = config.General.Mode,
                ExecutionPlan = new DispatchExecutionPlan
                {
                    UsesSnifferDispatcher = true,
                    UsesNatTable = true,
                    SupportsProcessLookupMode = true,
                    SupportsDnsDialer = config.Dns.Enable,
                },
            },
            Lifecycle = new NetworkLifecycleCatalog
            {
                SupportsHotReload = true,
                UsesListenerRecreateFlow = true,
                UsesTunnelUpdateFlow = true,
                UsesRuleProviderCallback = true,
            },
            Dependencies = new NetworkDependencyCatalog
            {
                Nat = new NatPlan
                {
                    Enabled = true,
                    SupportsUdpNatTable = true,
                    SupportsSessionTracking = true,
                },
                DnsDialer = new DnsDialerPlan
                {
                    Enabled = config.Dns.Enable,
                    UsesResolverService = true,
                    SupportsDirectNameServerPolicy = config.Dns.DirectNameServerFollowPolicy,
                },
                ProcessLookup = new ProcessLookupPlan
                {
                    Enabled = true,
                    Mode = config.General.FindProcessMode,
                    SupportsStrictMode = true,
                },
                SnifferDispatcher = new SnifferDispatcherPlan
                {
                    Enabled = config.Sniffer.Enable,
                    SupportsOverrideDestination = config.Sniffer.OverrideDestination,
                    SupportsForceDnsMapping = config.Sniffer.ForceDnsMapping,
                    SupportsParsePureIp = config.Sniffer.ParsePureIp,
                },
            },
        };
    }

    private static TunnelModeRuntime ParseMode(string mode)
        => mode.ToLowerInvariant() switch
        {
            "global" => TunnelModeRuntime.Global,
            "rule" => TunnelModeRuntime.Rule,
            "direct" => TunnelModeRuntime.Direct,
            _ => TunnelModeRuntime.Rule,
        };
}
