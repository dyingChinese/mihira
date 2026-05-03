using Mihira.Config.Models.Runtime;
using Mihira.Rules.Models;
using Mihira.Rules.Runtime;

namespace Mihira.Network.Models;

/// <summary>
/// Network 模块运行时目录。
/// <para>
/// 作为 `Config` + `Rules` 到 `Network` 的桥接输入。
/// </para>
/// </summary>
public sealed class NetworkRuntimeCatalog
{
    public required ListenerRuntimeCatalog Listeners { get; init; }
    public required TunnelRuntimeCatalog Tunnel { get; init; }
    public required DispatchRuntimeCatalog Dispatch { get; init; }
    public required NetworkLifecycleCatalog Lifecycle { get; init; }
    public required NetworkDependencyCatalog Dependencies { get; init; }
}

public sealed class ListenerRuntimeCatalog
{
    public required IReadOnlyDictionary<string, ListenerRuntimeNode> Definitions { get; init; }
    public required ListenerRuntimeState State { get; init; }
    public required ListenerRecreatePlan RecreatePlan { get; init; }
    public required InboundListenPlan InboundListen { get; init; }
    public required TunnelListenerPlan TunnelListener { get; init; }
}

public sealed class ListenerRuntimeNode
{
    public required string Name { get; init; }
    public required string Type { get; init; }
    public required string Listen { get; init; }
    public required IReadOnlyDictionary<string, object?> RawMapping { get; init; }
}

public sealed class TunnelRuntimeCatalog
{
    public required IReadOnlyList<RuleWrapperState> TopLevelRules { get; init; }
    public required IReadOnlyDictionary<string, IReadOnlyList<RuleWrapperState>> SubRules { get; init; }
    public required IReadOnlyDictionary<string, RuleProviderRuntimeNode> RuleProviders { get; init; }
    public required IReadOnlyDictionary<string, ProxyDefinitionConfig> Proxies { get; init; }
    public required IReadOnlyDictionary<string, ProxyProviderDefinitionConfig> ProxyProviders { get; init; }
    public required TunnelStatusRuntime Status { get; init; }
    public required TunnelModeRuntime Mode { get; init; }
    public required TunnelRuntimeState State { get; init; }
    public required TunnelUpdatePlan UpdatePlan { get; init; }
    public required TunnelQueuePlan QueuePlan { get; init; }
    public required TunnelCallbackPlan CallbackPlan { get; init; }
    public required TunnelIngressPlan IngressPlan { get; init; }
}

public sealed class DispatchRuntimeCatalog
{
    public required bool SniffingEnabled { get; init; }
    public required bool DnsEnabled { get; init; }
    public required string Mode { get; init; }
    public required DispatchExecutionPlan ExecutionPlan { get; init; }
}

public sealed class NetworkLifecycleCatalog
{
    public required bool SupportsHotReload { get; init; }
    public required bool UsesListenerRecreateFlow { get; init; }
    public required bool UsesTunnelUpdateFlow { get; init; }
    public required bool UsesRuleProviderCallback { get; init; }
}

public sealed class ListenerRecreatePlan
{
    public required bool AllowLan { get; init; }
    public required string BindAddress { get; init; }
    public required IReadOnlyList<string> RecreateOrder { get; init; }
}

public sealed class ListenerRuntimeState
{
    public required int ActiveListenerCount { get; init; }
    public required string CurrentBindAddress { get; init; }
    public required bool CurrentAllowLan { get; init; }
    public required int ReloadGeneration { get; init; }
    public required int RecreateGeneration { get; init; }
    public DateTimeOffset? LastReloadAt { get; init; }
    public DateTimeOffset? LastRecreateAt { get; init; }
}

public enum TunnelStatusRuntime
{
    Suspend,
    Inner,
    Running,
}

public enum TunnelModeRuntime
{
    Global,
    Rule,
    Direct,
}

public sealed class TunnelUpdatePlan
{
    public required bool SupportsRuleHotSwap { get; init; }
    public required bool SupportsProxyHotSwap { get; init; }
    public required bool SupportsListenerHotSwap { get; init; }
    public required bool UsesRuleUpdateCallback { get; init; }
}

public sealed class TunnelRuntimeState
{
    public required TunnelStatusRuntime CurrentStatus { get; init; }
    public required TunnelModeRuntime CurrentMode { get; init; }
    public required int ReloadGeneration { get; init; }
    public required int RuleHotSwapCount { get; init; }
    public required int ProxyHotSwapCount { get; init; }
    public required int ListenerHotSwapCount { get; init; }
    public DateTimeOffset? LastReloadAt { get; init; }
    public DateTimeOffset? LastRuleHotSwapAt { get; init; }
    public DateTimeOffset? LastProxyHotSwapAt { get; init; }
    public DateTimeOffset? LastListenerHotSwapAt { get; init; }
}

public sealed class TunnelQueuePlan
{
    public required int TcpQueueCapacity { get; init; }
    public required int UdpQueueCapacity { get; init; }
    public required int UdpWorkerCount { get; init; }
    public required bool UsesLazyTcpQueueInit { get; init; }
    public required bool UsesLazyUdpQueueInit { get; init; }
    public required bool UsesHashedUdpWorkerDispatch { get; init; }
}

public sealed class TunnelCallbackPlan
{
    public required bool HasRuleUpdateCallback { get; init; }
    public required bool EmitsProviderUpdates { get; init; }
    public required bool UsesConfigMutex { get; init; }
}

public sealed class TunnelIngressPlan
{
    public required bool SupportsTcpIngress { get; init; }
    public required bool SupportsUdpIngress { get; init; }
    public required bool WrapsInboundContext { get; init; }
}

public sealed class DispatchExecutionPlan
{
    public required bool UsesSnifferDispatcher { get; init; }
    public required bool UsesNatTable { get; init; }
    public required bool SupportsProcessLookupMode { get; init; }
    public required bool SupportsDnsDialer { get; init; }
}

public sealed class NetworkDependencyCatalog
{
    public required NatPlan Nat { get; init; }
    public required DnsDialerPlan DnsDialer { get; init; }
    public required ProcessLookupPlan ProcessLookup { get; init; }
    public required SnifferDispatcherPlan SnifferDispatcher { get; init; }
}

public sealed class NatPlan
{
    public required bool Enabled { get; init; }
    public required bool SupportsUdpNatTable { get; init; }
    public required bool SupportsSessionTracking { get; init; }
}

public sealed class DnsDialerPlan
{
    public required bool Enabled { get; init; }
    public required bool UsesResolverService { get; init; }
    public required bool SupportsDirectNameServerPolicy { get; init; }
}

public sealed class ProcessLookupPlan
{
    public required bool Enabled { get; init; }
    public required string Mode { get; init; }
    public required bool SupportsStrictMode { get; init; }
}

public sealed class SnifferDispatcherPlan
{
    public required bool Enabled { get; init; }
    public required bool SupportsOverrideDestination { get; init; }
    public required bool SupportsForceDnsMapping { get; init; }
    public required bool SupportsParsePureIp { get; init; }
}

public sealed class InboundListenPlan
{
    public required bool SupportsTfo { get; init; }
    public required bool SupportsMptcp { get; init; }
    public required bool UsesPreResolveValidation { get; init; }
    public required bool SupportsTcpListen { get; init; }
    public required bool SupportsPacketListen { get; init; }
    public required bool RewritesLocalhostBeforeListen { get; init; }
    public required bool RejectsNonIpHostAtListenStage { get; init; }
}

public sealed class TunnelListenerPlan
{
    public required bool SupportsTcpTunnelListener { get; init; }
    public required bool SupportsUdpTunnelListener { get; init; }
    public required bool ValidatesTargetAddress { get; init; }
    public required bool InjectsSpecialProxyAddition { get; init; }
    public required bool WrapsSocketAsInboundContext { get; init; }
    public required bool WrapsPacketAsInboundContext { get; init; }
    public required bool UsesBackgroundAcceptLoop { get; init; }
    public required bool UsesBackgroundReadLoop { get; init; }
}
