namespace Mihira.Config.Models.Raw;

/// <summary>
/// Mihomo 兼容原始配置模型。
/// <para>
/// 说明：
/// 1. 这是“默认值注入后”的有效 Raw 模型，不直接暴露第三方 YAML/JSON 类型。
/// 2. 字段命名尽量贴近 Mihomo 的 RawConfig / RawXXX 结构，便于 1:1 迁移与差异追踪。
/// 3. 本批次优先覆盖 Config 前置依赖最强的字段；更深层协议字段在后续模块迁移时继续扩展。
/// </para>
/// </summary>
public sealed class MihomoRawConfig
{
    public int Port { get; set; }
    public int SocksPort { get; set; }
    public int RedirPort { get; set; }
    public int TProxyPort { get; set; }
    public int MixedPort { get; set; }
    public string ShadowSocksConfig { get; set; } = string.Empty;
    public string VmessConfig { get; set; } = string.Empty;
    public bool InboundTfo { get; set; }
    public bool InboundMptcp { get; set; }
    public List<string> Authentication { get; set; } = [];
    public List<string> SkipAuthPrefixes { get; set; } = [];
    public List<string> LanAllowedIps { get; set; } = [];
    public List<string> LanDisAllowedIps { get; set; } = [];
    public bool AllowLan { get; set; }
    public string BindAddress { get; set; } = "*";
    public string Mode { get; set; } = "rule";
    public bool UnifiedDelay { get; set; }
    public string LogLevel { get; set; } = "info";
    public bool IPv6 { get; set; } = true;
    public string ExternalController { get; set; } = string.Empty;
    public string ExternalControllerPipe { get; set; } = string.Empty;
    public string ExternalControllerUnix { get; set; } = string.Empty;
    public string ExternalControllerTls { get; set; } = string.Empty;
    public RawCorsConfig ExternalControllerCors { get; set; } = new();
    public string ExternalUi { get; set; } = string.Empty;
    public string ExternalUiUrl { get; set; } = string.Empty;
    public string ExternalUiName { get; set; } = string.Empty;
    public string ExternalDohServer { get; set; } = string.Empty;
    public string Secret { get; set; } = string.Empty;
    public string Interface { get; set; } = string.Empty;
    public int RoutingMark { get; set; }
    public List<Dictionary<string, object?>> Tunnels { get; set; } = [];
    public bool GeoAutoUpdate { get; set; }
    public int GeoUpdateInterval { get; set; }
    public bool GeodataMode { get; set; }
    public string GeodataLoader { get; set; } = "memconservative";
    public string GeositeMatcher { get; set; } = string.Empty;
    public bool TcpConcurrent { get; set; }
    public string FindProcessMode { get; set; } = "strict";
    public string GlobalClientFingerprint { get; set; } = string.Empty;
    public string GlobalUa { get; set; } = string.Empty;
    public bool ETagSupport { get; set; }
    public int KeepAliveIdle { get; set; }
    public int KeepAliveInterval { get; set; }
    public bool DisableKeepAlive { get; set; }

    public Dictionary<string, Dictionary<string, object?>> ProxyProviders { get; set; } = [];
    public Dictionary<string, Dictionary<string, object?>> RuleProviders { get; set; } = [];
    public List<Dictionary<string, object?>> Proxies { get; set; } = [];
    public List<Dictionary<string, object?>> ProxyGroups { get; set; } = [];
    public List<string> Rules { get; set; } = [];
    public Dictionary<string, List<string>> SubRules { get; set; } = [];
    public List<Dictionary<string, object?>> Listeners { get; set; } = [];
    public Dictionary<string, object?> Hosts { get; set; } = [];

    public RawDnsConfig Dns { get; set; } = new();
    public RawNtpConfig Ntp { get; set; } = new();
    public RawTunConfig Tun { get; set; } = new();
    public RawTuicServerConfig TuicServer { get; set; } = new();
    public RawIpTablesConfig IpTables { get; set; } = new();
    public RawExperimentalConfig Experimental { get; set; } = new();
    public RawProfileConfig Profile { get; set; } = new();
    public RawGeoXUrlConfig GeoXUrl { get; set; } = new();
    public RawSnifferConfig Sniffer { get; set; } = new();
    public RawTlsConfig Tls { get; set; } = new();
}

public sealed class RawCorsConfig
{
    public List<string> AllowOrigins { get; set; } = [];
    public bool AllowPrivateNetwork { get; set; }
}

public sealed class RawDnsConfig
{
    public bool Enable { get; set; }
    public bool PreferH3 { get; set; }
    public bool IPv6 { get; set; }
    public uint IPv6Timeout { get; set; }
    public bool UseHosts { get; set; }
    public bool UseSystemHosts { get; set; }
    public bool RespectRules { get; set; }
    public List<string> NameServer { get; set; } = [];
    public List<string> Fallback { get; set; } = [];
    public RawFallbackFilterConfig FallbackFilter { get; set; } = new();
    public string Listen { get; set; } = string.Empty;
    public string EnhancedMode { get; set; } = "redir-host";
    public string FakeIpRange { get; set; } = string.Empty;
    public string FakeIpRange6 { get; set; } = string.Empty;
    public List<string> FakeIpFilter { get; set; } = [];
    public string FakeIpFilterMode { get; set; } = "blacklist";
    public int FakeIpTtl { get; set; }
    public List<string> DefaultNameserver { get; set; } = [];
    public string CacheAlgorithm { get; set; } = string.Empty;
    public int CacheMaxSize { get; set; }
    public Dictionary<string, object?> NameServerPolicy { get; set; } = [];
    public List<string> ProxyServerNameserver { get; set; } = [];
    public Dictionary<string, object?> ProxyServerNameserverPolicy { get; set; } = [];
    public List<string> DirectNameserver { get; set; } = [];
    public bool DirectNameserverFollowPolicy { get; set; }
}

public sealed class RawFallbackFilterConfig
{
    public bool GeoIp { get; set; }
    public string GeoIpCode { get; set; } = "CN";
    public List<string> IpCidr { get; set; } = [];
    public List<string> Domain { get; set; } = [];
    public List<string> GeoSite { get; set; } = [];
}

public sealed class RawNtpConfig
{
    public bool Enable { get; set; }
    public string Server { get; set; } = string.Empty;
    public int Port { get; set; }
    public int Interval { get; set; }
    public string DialerProxy { get; set; } = string.Empty;
    public bool WriteToSystem { get; set; }
}

public sealed class RawTunConfig
{
    public bool Enable { get; set; }
    public string Device { get; set; } = string.Empty;
    public string Stack { get; set; } = "gvisor";
    public List<string> DnsHijack { get; set; } = [];
    public bool AutoRoute { get; set; }
    public bool AutoDetectInterface { get; set; }
    public List<string> Inet6Address { get; set; } = [];
    public bool RecvMsgX { get; set; }
    public bool SendMsgX { get; set; }
}

public sealed class RawTuicServerConfig
{
    public bool Enable { get; set; }
    public string Listen { get; set; } = string.Empty;
    public List<string> Token { get; set; } = [];
    public Dictionary<string, string> Users { get; set; } = [];
    public string Certificate { get; set; } = string.Empty;
    public string PrivateKey { get; set; } = string.Empty;
    public string CongestionController { get; set; } = string.Empty;
    public int MaxIdleTime { get; set; }
    public int AuthenticationTimeout { get; set; }
    public List<string> Alpn { get; set; } = [];
    public int MaxUdpRelayPacketSize { get; set; }
    public int Cwnd { get; set; }
}

public sealed class RawIpTablesConfig
{
    public bool Enable { get; set; }
    public string InboundInterface { get; set; } = string.Empty;
    public List<string> Bypass { get; set; } = [];
    public bool DnsRedirect { get; set; }
}

public sealed class RawExperimentalConfig
{
    public bool QuicGoDisableGso { get; set; }
    public bool QuicGoDisableEcn { get; set; }
    public bool Ip4PEnable { get; set; }
}

public sealed class RawProfileConfig
{
    public bool StoreSelected { get; set; }
    public bool StoreFakeIp { get; set; }
}

public sealed class RawGeoXUrlConfig
{
    public string GeoIp { get; set; } = string.Empty;
    public string Mmdb { get; set; } = string.Empty;
    public string Asn { get; set; } = string.Empty;
    public string GeoSite { get; set; } = string.Empty;
}

public sealed class RawSnifferConfig
{
    public bool Enable { get; set; }
    public bool OverrideDestination { get; set; }
    public List<string> Sniffing { get; set; } = [];
    public List<string> ForceDomain { get; set; } = [];
    public List<string> SkipSrcAddress { get; set; } = [];
    public List<string> SkipDstAddress { get; set; } = [];
    public List<string> SkipDomain { get; set; } = [];
    public List<string> PortWhitelist { get; set; } = [];
    public bool ForceDnsMapping { get; set; }
    public bool ParsePureIp { get; set; }
    public Dictionary<string, RawSniffingSectionConfig> Sniff { get; set; } = [];
}

public sealed class RawSniffingSectionConfig
{
    public List<string> Ports { get; set; } = [];
    public bool? OverrideDestination { get; set; }
}

public sealed class RawTlsConfig
{
    public string Certificate { get; set; } = string.Empty;
    public string PrivateKey { get; set; } = string.Empty;
    public string ClientAuthType { get; set; } = string.Empty;
    public string ClientAuthCert { get; set; } = string.Empty;
    public string EchKey { get; set; } = string.Empty;
    public List<string> CustomTrustCertificates { get; set; } = [];
}

