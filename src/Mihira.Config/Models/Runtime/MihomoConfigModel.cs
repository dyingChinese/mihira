namespace Mihira.Config.Models.Runtime;

/// <summary>
/// 经过“默认值 + 兼容解析 + 基础校验”后的运行时配置快照。
/// <para>
/// 该对象是 Config 模块向后续 Rules / Network / Protocols 模块提供的标准化输入。
/// </para>
/// </summary>
public sealed class MihomoConfigModel
{
    public required GeneralConfig General { get; init; }
    public required ControllerConfig Controller { get; init; }
    public required ExperimentalConfig Experimental { get; init; }
    public required IpTablesConfig IpTables { get; init; }
    public required NtpConfig Ntp { get; init; }
    public required DnsConfig Dns { get; init; }
    public required ProfileConfig Profile { get; init; }
    public required TlsConfig Tls { get; init; }
    public required SnifferConfig Sniffer { get; init; }
    public required IReadOnlyList<AuthUserConfig> Users { get; init; }
    public required HostMappingsConfig Hosts { get; init; }
    public required ProxyCatalogConfig Proxies { get; init; }
    public required RuleCatalogConfig Rules { get; init; }
    public required ListenerCatalogConfig Listeners { get; init; }

    /// <summary>
    /// 暂存的原始对象集合，等待 Rules / Network / Protocols 模块完成后继续做 1:1 深解析。
    /// </summary>
    public required DeferredConfigCollections Deferred { get; init; }
    public required DeferredConfigPlan DeferredPlan { get; init; }
}

public sealed class GeneralConfig
{
    public required InboundConfig Inbound { get; init; }
    public required string Mode { get; init; }
    public required bool UnifiedDelay { get; init; }
    public required string LogLevel { get; init; }
    public required bool IPv6 { get; init; }
    public required string InterfaceName { get; init; }
    public required int RoutingMark { get; init; }
    public required GeoXUrlConfig GeoXUrl { get; init; }
    public required bool GeoAutoUpdate { get; init; }
    public required int GeoUpdateInterval { get; init; }
    public required bool GeodataMode { get; init; }
    public required string GeodataLoader { get; init; }
    public required string GeositeMatcher { get; init; }
    public required bool TcpConcurrent { get; init; }
    public required string FindProcessMode { get; init; }
    public required string GlobalClientFingerprint { get; init; }
    public required string GlobalUa { get; init; }
    public required bool ETagSupport { get; init; }
    public required int KeepAliveIdle { get; init; }
    public required int KeepAliveInterval { get; init; }
    public required bool DisableKeepAlive { get; init; }
    public required TunRuntimeConfig Tun { get; init; }
    public required TuicServerRuntimeConfig TuicServer { get; init; }
}

public sealed class InboundConfig
{
    public required int Port { get; init; }
    public required int SocksPort { get; init; }
    public required int RedirPort { get; init; }
    public required int TProxyPort { get; init; }
    public required int MixedPort { get; init; }
    public required string ShadowSocksConfig { get; init; }
    public required string VmessConfig { get; init; }
    public required IReadOnlyList<string> Authentication { get; init; }
    public required IReadOnlyList<string> SkipAuthPrefixes { get; init; }
    public required IReadOnlyList<string> LanAllowedIps { get; init; }
    public required IReadOnlyList<string> LanDisAllowedIps { get; init; }
    public required bool AllowLan { get; init; }
    public required string BindAddress { get; init; }
    public required bool InboundTfo { get; init; }
    public required bool InboundMptcp { get; init; }
}

public sealed class ControllerConfig
{
    public required string ExternalController { get; init; }
    public required string ExternalControllerTls { get; init; }
    public required string ExternalControllerUnix { get; init; }
    public required string ExternalControllerPipe { get; init; }
    public required string ExternalUi { get; init; }
    public required string ExternalUiUrl { get; init; }
    public required string ExternalUiName { get; init; }
    public required string ExternalDohServer { get; init; }
    public required string Secret { get; init; }
    public required CorsConfig Cors { get; init; }
}

public sealed class CorsConfig
{
    public required IReadOnlyList<string> AllowOrigins { get; init; }
    public required bool AllowPrivateNetwork { get; init; }
}

public sealed class ExperimentalConfig
{
    public required bool QuicGoDisableGso { get; init; }
    public required bool QuicGoDisableEcn { get; init; }
    public required bool Ip4PEnable { get; init; }
}

public sealed class IpTablesConfig
{
    public required bool Enable { get; init; }
    public required string InboundInterface { get; init; }
    public required IReadOnlyList<string> Bypass { get; init; }
    public required bool DnsRedirect { get; init; }
}

public sealed class NtpConfig
{
    public required bool Enable { get; init; }
    public required string Server { get; init; }
    public required int Port { get; init; }
    public required int Interval { get; init; }
    public required string DialerProxy { get; init; }
    public required bool WriteToSystem { get; init; }
}

public sealed class GeoXUrlConfig
{
    public required string GeoIp { get; init; }
    public required string Mmdb { get; init; }
    public required string Asn { get; init; }
    public required string GeoSite { get; init; }
}

public sealed class DnsConfig
{
    public required bool Enable { get; init; }
    public required bool PreferH3 { get; init; }
    public required bool IPv6 { get; init; }
    public required uint IPv6Timeout { get; init; }
    public required bool UseHosts { get; init; }
    public required bool UseSystemHosts { get; init; }
    public required string Listen { get; init; }
    public required string EnhancedMode { get; init; }
    public required string CacheAlgorithm { get; init; }
    public required int CacheMaxSize { get; init; }
    public required IReadOnlyList<DnsNameServerConfig> NameServers { get; init; }
    public required IReadOnlyList<DnsNameServerConfig> FallbackNameServers { get; init; }
    public required IReadOnlyList<DnsNameServerConfig> DefaultNameServers { get; init; }
    public required IReadOnlyList<DnsNameServerConfig> ProxyServerNameServers { get; init; }
    public required IReadOnlyList<DnsNameServerConfig> DirectNameServers { get; init; }
    public required bool DirectNameServerFollowPolicy { get; init; }
    public required IReadOnlyList<DnsPolicyConfig> NameServerPolicies { get; init; }
    public required IReadOnlyList<DnsPolicyConfig> ProxyServerPolicies { get; init; }
    public required string FakeIpRange { get; init; }
    public required string FakeIpRange6 { get; init; }
    public required string FakeIpFilterMode { get; init; }
    public required int FakeIpTtl { get; init; }
    public required IReadOnlyList<string> FakeIpFilter { get; init; }
    public IReadOnlyList<DnsMatcherPlan> FakeIpFilterMatchers { get; init; } = [];
    public required DnsFallbackFilterRuntimeConfig FallbackFilter { get; init; }
}

public sealed class DnsNameServerConfig
{
    public required string Net { get; init; }
    public required string Addr { get; init; }
    public required string ProxyName { get; init; }
    public required IReadOnlyDictionary<string, string> Params { get; init; }
    public required bool PreferH3 { get; init; }

    public string IdentityKey()
        => $"{Net}|{Addr}|{ProxyName}|{PreferH3}|{string.Join("&", Params.OrderBy(x => x.Key).Select(x => $"{x.Key}={x.Value}"))}";
}

public sealed class DnsPolicyConfig
{
    public required string Matcher { get; init; }
    public required IReadOnlyList<DnsNameServerConfig> NameServers { get; init; }
    public DnsMatcherPlan? MatcherPlan { get; init; }
}

public sealed class DnsFallbackFilterRuntimeConfig
{
    public required bool GeoIp { get; init; }
    public required string GeoIpCode { get; init; }
    public required IReadOnlyList<string> IpCidrs { get; init; }
    public IReadOnlyList<DnsIpCidrPlan> IpCidrPlans { get; init; } = [];
    public required IReadOnlyList<string> Domains { get; init; }
    public IReadOnlyList<DnsMatcherPlan> DomainMatchers { get; init; } = [];
    public required IReadOnlyList<string> GeoSites { get; init; }
}

public sealed class DnsMatcherPlan
{
    public required string Raw { get; init; }
    public required string Normalized { get; init; }
    public required DnsMatcherKind Kind { get; init; }
}

public enum DnsMatcherKind
{
    Literal,
    Wildcard,
}

public sealed class DnsIpCidrPlan
{
    public required string Raw { get; init; }
    public required string Prefix { get; init; }
    public required DnsAddressFamily AddressFamily { get; init; }
}

public enum DnsAddressFamily
{
    IPv4,
    IPv6,
}

public sealed class ProfileConfig
{
    public required bool StoreSelected { get; init; }
    public required bool StoreFakeIp { get; init; }
}

public sealed class TlsConfig
{
    public required string Certificate { get; init; }
    public required string PrivateKey { get; init; }
    public required string ClientAuthType { get; init; }
    public required string ClientAuthCert { get; init; }
    public required string EchKey { get; init; }
    public required IReadOnlyList<string> CustomTrustCertificates { get; init; }
}

public sealed class SnifferConfig
{
    public required bool Enable { get; init; }
    public required bool OverrideDestination { get; init; }
    public required bool ForceDnsMapping { get; init; }
    public required bool ParsePureIp { get; init; }
    public required IReadOnlyList<string> Sniffing { get; init; }
    public required IReadOnlyDictionary<string, SnifferSectionConfig> Sniff { get; init; }
    public required IReadOnlyList<string> ForceDomain { get; init; }
    public required IReadOnlyList<string> SkipSrcAddress { get; init; }
    public required IReadOnlyList<string> SkipDstAddress { get; init; }
    public required IReadOnlyList<string> SkipDomain { get; init; }
    public required IReadOnlyList<string> PortWhitelist { get; init; }
}

public sealed class SnifferSectionConfig
{
    public required IReadOnlyList<string> Ports { get; init; }
    public required bool OverrideDestination { get; init; }
}

public sealed class TunRuntimeConfig
{
    public required bool Enable { get; init; }
    public required string Device { get; init; }
    public required string Stack { get; init; }
    public required IReadOnlyList<string> DnsHijack { get; init; }
    public required bool AutoRoute { get; init; }
    public required bool AutoDetectInterface { get; init; }
    public required IReadOnlyList<string> Inet4Address { get; init; }
    public required IReadOnlyList<string> Inet6Address { get; init; }
    public required bool RecvMsgX { get; init; }
    public required bool SendMsgX { get; init; }
}

public sealed class TuicServerRuntimeConfig
{
    public required bool Enable { get; init; }
    public required string Listen { get; init; }
    public required IReadOnlyList<string> Token { get; init; }
    public required IReadOnlyDictionary<string, string> Users { get; init; }
    public required string Certificate { get; init; }
    public required string PrivateKey { get; init; }
    public required string CongestionController { get; init; }
    public required int MaxIdleTime { get; init; }
    public required int AuthenticationTimeout { get; init; }
    public required IReadOnlyList<string> Alpn { get; init; }
    public required int MaxUdpRelayPacketSize { get; init; }
    public required int Cwnd { get; init; }
}

public sealed class AuthUserConfig
{
    public required string User { get; init; }
    public required string Password { get; init; }
}

public sealed class HostMappingsConfig
{
    public required IReadOnlyDictionary<string, HostMappingEntry> Entries { get; init; }
}

public sealed class HostMappingEntry
{
    public required string Domain { get; init; }
    public required bool IsDomainAlias { get; init; }
    public required string? AliasTarget { get; init; }
    public required IReadOnlyList<string> IpAddresses { get; init; }
}

public sealed class ProxyCatalogConfig
{
    public required IReadOnlyDictionary<string, ProxyDefinitionConfig> Definitions { get; init; }
    public required IReadOnlyDictionary<string, ProxyProviderDefinitionConfig> Providers { get; init; }
    public required IReadOnlyDictionary<string, ProxyGroupDefinitionConfig> Groups { get; init; }
    public required IReadOnlyList<string> OrderedProxyNames { get; init; }
    public required IReadOnlyList<string> AllProxyNames { get; init; }
    public required IReadOnlyList<string> AllProviderNames { get; init; }
    public required bool HasGlobalGroup { get; init; }
}

public sealed class ProxyDefinitionConfig
{
    public required string Name { get; init; }
    public required string Kind { get; init; }
    public required bool IsBuiltin { get; init; }
    public required bool IsProxyGroup { get; init; }
    public required string? DialerProxy { get; init; }
    public required IReadOnlyDictionary<string, object?> RawMapping { get; init; }
}

public sealed class ProxyProviderDefinitionConfig
{
    public required string Name { get; init; }
    public required string Type { get; init; }
    public required string Path { get; init; }
    public required string Url { get; init; }
    public required string Proxy { get; init; }
    public required int IntervalSeconds { get; init; }
    public required string Filter { get; init; }
    public required string ExcludeFilter { get; init; }
    public required string ExcludeType { get; init; }
    public required IReadOnlyList<string> ExcludeTypes { get; init; }
    public required string DialerProxy { get; init; }
    public required long SizeLimit { get; init; }
    public required IReadOnlyList<IReadOnlyDictionary<string, object?>> Payload { get; init; }
    public required IReadOnlyList<string> FilterExpressions { get; init; }
    public required IReadOnlyList<string> ExcludeFilterExpressions { get; init; }
    public ProxyRegexPlan? FilterPlan { get; init; }
    public ProxyRegexPlan? ExcludeFilterPlan { get; init; }
    public ProxyExcludeTypePlan? ExcludeTypePlan { get; init; }
    public required ProxyProviderParsePipelineConfig ParsePipeline { get; init; }
    public required ProxyProviderHealthCheckConfig HealthCheck { get; init; }
    public required ProxyOverrideConfig Override { get; init; }
    public required IReadOnlyDictionary<string, IReadOnlyList<string>> Header { get; init; }
    public required ProxyProviderFetchPlanConfig FetchPlan { get; init; }
    public required IReadOnlyDictionary<string, object?> RawMapping { get; init; }
}

public sealed class ProxyProviderParsePipelineConfig
{
    public required IReadOnlyList<string> ExcludeTypes { get; init; }
    public required IReadOnlyList<string> FilterRegexes { get; init; }
    public required IReadOnlyList<string> ExcludeFilterRegexes { get; init; }
    public ProxyRegexPlan? FilterPlan { get; init; }
    public ProxyRegexPlan? ExcludeFilterPlan { get; init; }
    public ProxyExcludeTypePlan? ExcludeTypePlan { get; init; }
    public required string DialerProxyInjection { get; init; }
    public required bool RequiresAtLeastOneMatchWhenFilterProvided { get; init; }
    public required ProxyOverrideConfig OverridePlan { get; init; }
}

public sealed class ProxyProviderHealthCheckConfig
{
    public required bool Enable { get; init; }
    public required string Url { get; init; }
    public required int IntervalSeconds { get; init; }
    public required int Timeout { get; init; }
    public required bool Lazy { get; init; }
    public required string ExpectedStatus { get; init; }
    public HttpStatusExpectationPlan? ExpectedStatusPlan { get; init; }
}

public sealed class ProxyGroupDefinitionConfig
{
    public required string Name { get; init; }
    public required string Type { get; init; }
    public required IReadOnlyList<string> Proxies { get; init; }
    public required IReadOnlyList<string> Use { get; init; }
    public required string Url { get; init; }
    public required int IntervalSeconds { get; init; }
    public required int Timeout { get; init; }
    public required int MaxFailedTimes { get; init; }
    public required bool Lazy { get; init; }
    public required bool DisableUdp { get; init; }
    public required string Filter { get; init; }
    public required string ExcludeFilter { get; init; }
    public required string ExcludeType { get; init; }
    public required string ExpectedStatus { get; init; }
    public required bool IncludeAll { get; init; }
    public required bool IncludeAllProxies { get; init; }
    public required bool IncludeAllProviders { get; init; }
    public required bool Hidden { get; init; }
    public required string Icon { get; init; }
    public required IReadOnlyList<string> FilterExpressions { get; init; }
    public required IReadOnlyList<string> ExcludeFilterExpressions { get; init; }
    public ProxyRegexPlan? FilterPlan { get; init; }
    public ProxyRegexPlan? ExcludeFilterPlan { get; init; }
    public HttpStatusExpectationPlan? ExpectedStatusPlan { get; init; }
    public required string EffectiveUrl { get; init; }
    public required int EffectiveIntervalSeconds { get; init; }
    public required string EffectiveExpectedStatus { get; init; }
    public HttpStatusExpectationPlan? EffectiveExpectedStatusPlan { get; init; }
    public required IReadOnlyList<string> EffectiveUseProviders { get; init; }
    public required IReadOnlyList<string> EffectiveProxies { get; init; }
    public required bool RegistersHealthCheckToProviders { get; init; }
    public required ProviderHealthCheckRegistrationPlanConfig? ProviderHealthCheckRegistration { get; init; }
    public required IReadOnlyDictionary<string, object?> RawMapping { get; init; }
}

public sealed class ProxyProviderFetchPlanConfig
{
    public required string VehicleType { get; init; }
    public required bool SupportsUpdate { get; init; }
    public required bool UsesRemoteSource { get; init; }
    public required bool UsesInlinePayload { get; init; }
    public required string ResolvedPath { get; init; }
    public required string SourceUrl { get; init; }
    public required int RefreshIntervalSeconds { get; init; }
    public required string DownloadProxy { get; init; }
    public required long SizeLimit { get; init; }
    public required ProviderLifecyclePlanConfig Lifecycle { get; init; }
    public required PathSafetyPlanConfig PathSafety { get; init; }
}

public sealed class ProxyOverrideConfig
{
    public required bool? Tfo { get; init; }
    public required bool? Mptcp { get; init; }
    public required bool? Udp { get; init; }
    public required bool? UdpOverTcp { get; init; }
    public required string? Up { get; init; }
    public required string? Down { get; init; }
    public required string? DialerProxy { get; init; }
    public required bool? SkipCertVerify { get; init; }
    public required string? InterfaceName { get; init; }
    public required int? RoutingMark { get; init; }
    public required string? IpVersion { get; init; }
    public required string? AdditionalPrefix { get; init; }
    public required string? AdditionalSuffix { get; init; }
    public required IReadOnlyList<ProxyNameRewriteRuleConfig> ProxyNameRules { get; init; }
    public required IReadOnlyDictionary<string, object?> RawMapping { get; init; }
}

public sealed class ProxyNameRewriteRuleConfig
{
    public required string Pattern { get; init; }
    public required string Target { get; init; }
}

public sealed class RuleCatalogConfig
{
    public required IReadOnlyDictionary<string, RuleProviderDefinitionConfig> Providers { get; init; }
    public required IReadOnlyDictionary<string, IReadOnlyList<ParsedRuleConfig>> SubRules { get; init; }
    public required IReadOnlyList<ParsedRuleConfig> TopLevelRules { get; init; }
}

public sealed class RuleProviderDefinitionConfig
{
    public required string Name { get; init; }
    public required string Type { get; init; }
    public required string Behavior { get; init; }
    public RuleProviderBehaviorPlan? BehaviorPlan { get; init; }
    public required string Format { get; init; }
    public required string Path { get; init; }
    public required string Url { get; init; }
    public required string Proxy { get; init; }
    public required int IntervalSeconds { get; init; }
    public required long SizeLimit { get; init; }
    public required IReadOnlyList<string> Payload { get; init; }
    public ProviderSourcePlan? SourcePlan { get; init; }
    public required IReadOnlyDictionary<string, IReadOnlyList<string>> Header { get; init; }
    public ProviderHeaderPlan? HeaderPlan { get; init; }
    public required RuleProviderFetchPlanConfig FetchPlan { get; init; }
    public required IReadOnlyDictionary<string, object?> RawMapping { get; init; }
}

public sealed class RuleProviderFetchPlanConfig
{
    public required string VehicleType { get; init; }
    public required bool SupportsUpdate { get; init; }
    public required bool UsesRemoteSource { get; init; }
    public required bool UsesInlinePayload { get; init; }
    public required bool UsesFallbackPayload { get; init; }
    public required string ResolvedPath { get; init; }
    public required string SourceUrl { get; init; }
    public required int RefreshIntervalSeconds { get; init; }
    public required string DownloadProxy { get; init; }
    public required long SizeLimit { get; init; }
    public required ProviderLifecyclePlanConfig Lifecycle { get; init; }
    public required PathSafetyPlanConfig PathSafety { get; init; }
}

public sealed class ProviderLifecyclePlanConfig
{
    public required bool InitialReadsLocalFileFirst { get; init; }
    public required bool FallbackToRemoteOnInitialFailure { get; init; }
    public required bool WritesCacheOnRemoteUpdate { get; init; }
    public required bool WatchesFileChanges { get; init; }
    public required bool StartsPollingLoop { get; init; }
    public required bool UsesBackoffRetry { get; init; }
    public required int MinBackoffSeconds { get; init; }
    public required int MaxBackoffSeconds { get; init; }
}

public sealed class ProviderHealthCheckRegistrationPlanConfig
{
    public required string Url { get; init; }
    public required string ExpectedStatus { get; init; }
    public HttpStatusExpectationPlan? ExpectedStatusPlan { get; init; }
    public required IReadOnlyList<string> FilterRegexes { get; init; }
    public ProxyRegexPlan? FilterPlan { get; init; }
    public required int IntervalSeconds { get; init; }
    public required IReadOnlyList<string> TargetProviders { get; init; }
}

public sealed class ProxyRegexPlan
{
    public required string Raw { get; init; }
    public required IReadOnlyList<string> Expressions { get; init; }
}

public sealed class RuleProviderBehaviorPlan
{
    public required string Raw { get; init; }
    public required RuleProviderBehaviorKind Kind { get; init; }
}

public enum RuleProviderBehaviorKind
{
    Domain,
    IpCidr,
    Classical,
}

public sealed class ProviderSourcePlan
{
    public required string VehicleType { get; init; }
    public required bool UsesLocalPath { get; init; }
    public required bool UsesRemoteUrl { get; init; }
    public required bool UsesInlinePayload { get; init; }
    public string? Path { get; init; }
    public string? Url { get; init; }
}

public sealed class ProviderHeaderPlan
{
    public required int EntryCount { get; init; }
    public required IReadOnlyList<string> HeaderNames { get; init; }
}

public sealed class ProxyExcludeTypePlan
{
    public required string Raw { get; init; }
    public required IReadOnlyList<string> Types { get; init; }
}

public sealed class HttpStatusExpectationPlan
{
    public required string Raw { get; init; }
    public required HttpStatusExpectationKind Kind { get; init; }
    public int? StartStatusCode { get; init; }
    public int? EndStatusCode { get; init; }
}

public enum HttpStatusExpectationKind
{
    Any,
    Single,
    Range,
}

public sealed class PathSafetyPlanConfig
{
    public required bool RequiresSafePathCheck { get; init; }
    public required bool RejectsAbsolutePathOutsideSafeRoots { get; init; }
    public required string HomeRootPlaceholder { get; init; }
    public required IReadOnlyList<string> AllowedRootPlaceholders { get; init; }
    public required string OriginalPath { get; init; }
    public required string ResolvedPath { get; init; }
}

public sealed class ParsedRuleConfig
{
    public required string RawText { get; init; }
    public required int Index { get; init; }
    public required string FormatScope { get; init; }
    public required string Type { get; init; }
    public required string Payload { get; init; }
    public required string Target { get; init; }
    public required IReadOnlyList<string> Parameters { get; init; }
    public required string TargetKind { get; init; }
    public required IReadOnlyList<string> ReferencedRuleProviders { get; init; }
    public required bool IsTopLevelWrapped { get; init; }
}

public sealed class ListenerCatalogConfig
{
    public required IReadOnlyDictionary<string, ListenerDefinitionConfig> Definitions { get; init; }
}

public sealed class ListenerDefinitionConfig
{
    public required string Name { get; init; }
    public required string Type { get; init; }
    public required string Listen { get; init; }
    public required IReadOnlyDictionary<string, object?> RawMapping { get; init; }
}

public sealed class DeferredConfigCollections
{
    public required IReadOnlyDictionary<string, object?> Hosts { get; init; }
    public required IReadOnlyList<Dictionary<string, object?>> Tunnels { get; init; }
    public required IReadOnlyDictionary<string, Dictionary<string, object?>> ProxyProviders { get; init; }
    public required IReadOnlyDictionary<string, Dictionary<string, object?>> RuleProviders { get; init; }
    public required IReadOnlyList<Dictionary<string, object?>> Proxies { get; init; }
    public required IReadOnlyList<Dictionary<string, object?>> ProxyGroups { get; init; }
    public required IReadOnlyList<string> Rules { get; init; }
    public required IReadOnlyDictionary<string, List<string>> SubRules { get; init; }
    public required IReadOnlyList<Dictionary<string, object?>> Listeners { get; init; }
}

public sealed class DeferredConfigPlan
{
    public required IReadOnlyList<DeferredConfigEntryPlan> Entries { get; init; }
}

public sealed class DeferredConfigEntryPlan
{
    public required string Name { get; init; }
    public required int EntryCount { get; init; }
    public required bool HasEntries { get; init; }
    public required DeferredConfigRebuildStage RebuildStage { get; init; }
}

public enum DeferredConfigRebuildStage
{
    ConfigOnly,
    Rules,
    Network,
    Protocols,
}
