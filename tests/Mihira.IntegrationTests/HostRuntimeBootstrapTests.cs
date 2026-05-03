using Mihira.Core.Logging;
using Mihira.Core.Observability;
using Mihira.Config.Models.Runtime;
using Mihira.Network.Runtime;
using Mihira.Protocols.Runtime;
using Mihira.Rules.Runtime;

namespace Mihira.IntegrationTests;

public sealed class HostRuntimeBootstrapTests
{
    [Xunit.Fact]
    public void HostRuntimeBootstrap_Should_Create_Default_Runtime_Composition()
    {
        var composition = Mihira.Host.HostRuntimeBootstrap.CreateDefault(new TestLogger());

        Assert.IsType<LoggerRuntimeEventSink>(composition.EventSink);
        Assert.IsType<DefaultRuleEngine>(composition.RuleEngine);
        Assert.IsType<DefaultProtocolFactory>(composition.ProtocolFactory);
        Assert.IsType<DefaultProtocolGroupSelector>(composition.GroupSelector);
        Assert.IsType<BidirectionalStreamForwarder>(composition.Forwarder);
        Assert.IsType<DefaultNetworkDispatcher>(composition.Dispatcher);
        Assert.IsType<RuleDrivenNetworkDispatcher>(composition.RuleDrivenDispatcher);
    }

    [Xunit.Fact]
    public void HostRuntimeBootstrap_Should_Create_Runtime_Composition_From_Config()
    {
        var composition = Mihira.Host.HostRuntimeBootstrap.CreateFromConfig(CreateConfig(), new TestLogger());

        Assert.NotNull(composition.Config);
        Assert.NotNull(composition.RuleCatalog);
        Assert.NotNull(composition.NetworkCatalog);
        Assert.NotNull(composition.ProtocolCatalog);
        Assert.NotEmpty(composition.RuleWrapperCatalog.TopLevelRules);
        Assert.Contains("DIRECT", composition.ProtocolCatalog.Outbounds.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.IsType<DefaultRuleEngine>(composition.RuleEngine);
        Assert.IsType<RuleDrivenNetworkDispatcher>(composition.RuleDrivenDispatcher);
    }

    private static MihomoConfigModel CreateConfig()
    {
        return new MihomoConfigModel
        {
            General = new GeneralConfig
            {
                Inbound = new InboundConfig
                {
                    Port = 0,
                    SocksPort = 0,
                    RedirPort = 0,
                    TProxyPort = 0,
                    MixedPort = 0,
                    ShadowSocksConfig = string.Empty,
                    VmessConfig = string.Empty,
                    Authentication = [],
                    SkipAuthPrefixes = [],
                    LanAllowedIps = [],
                    LanDisAllowedIps = [],
                    AllowLan = false,
                    BindAddress = "*",
                    InboundTfo = false,
                    InboundMptcp = false,
                },
                Mode = "rule",
                UnifiedDelay = false,
                LogLevel = "info",
                IPv6 = true,
                InterfaceName = string.Empty,
                RoutingMark = 0,
                GeoXUrl = new GeoXUrlConfig { GeoIp = "", Mmdb = "", Asn = "", GeoSite = "" },
                GeoAutoUpdate = false,
                GeoUpdateInterval = 0,
                GeodataMode = false,
                GeodataLoader = "memconservative",
                GeositeMatcher = string.Empty,
                TcpConcurrent = false,
                FindProcessMode = "strict",
                GlobalClientFingerprint = string.Empty,
                GlobalUa = string.Empty,
                ETagSupport = false,
                KeepAliveIdle = 0,
                KeepAliveInterval = 0,
                DisableKeepAlive = false,
                Tun = new TunRuntimeConfig
                {
                    Enable = false,
                    Device = string.Empty,
                    Stack = string.Empty,
                    DnsHijack = [],
                    AutoRoute = false,
                    AutoDetectInterface = false,
                    Inet4Address = [],
                    Inet6Address = [],
                    RecvMsgX = false,
                    SendMsgX = false,
                },
                TuicServer = new TuicServerRuntimeConfig
                {
                    Enable = false,
                    Listen = string.Empty,
                    Token = [],
                    Users = new Dictionary<string, string>(),
                    Certificate = string.Empty,
                    PrivateKey = string.Empty,
                    CongestionController = string.Empty,
                    MaxIdleTime = 0,
                    AuthenticationTimeout = 0,
                    Alpn = [],
                    MaxUdpRelayPacketSize = 0,
                    Cwnd = 0,
                },
            },
            Controller = new ControllerConfig
            {
                ExternalController = string.Empty,
                ExternalControllerTls = string.Empty,
                ExternalControllerUnix = string.Empty,
                ExternalControllerPipe = string.Empty,
                ExternalUi = string.Empty,
                ExternalUiUrl = string.Empty,
                ExternalUiName = string.Empty,
                ExternalDohServer = string.Empty,
                Secret = string.Empty,
                Cors = new CorsConfig { AllowOrigins = [], AllowPrivateNetwork = false },
            },
            Experimental = new ExperimentalConfig { QuicGoDisableGso = false, QuicGoDisableEcn = false, Ip4PEnable = false },
            IpTables = new IpTablesConfig { Enable = false, InboundInterface = string.Empty, Bypass = [], DnsRedirect = false },
            Ntp = new NtpConfig { Enable = false, Server = string.Empty, Port = 0, Interval = 0, DialerProxy = string.Empty, WriteToSystem = false },
            Dns = new DnsConfig
            {
                Enable = true,
                PreferH3 = false,
                IPv6 = false,
                IPv6Timeout = 0,
                UseHosts = true,
                UseSystemHosts = true,
                Listen = string.Empty,
                EnhancedMode = string.Empty,
                CacheAlgorithm = string.Empty,
                CacheMaxSize = 0,
                NameServers = [],
                FallbackNameServers = [],
                DefaultNameServers = [],
                ProxyServerNameServers = [],
                DirectNameServers = [],
                DirectNameServerFollowPolicy = false,
                NameServerPolicies = [],
                ProxyServerPolicies = [],
                FakeIpRange = string.Empty,
                FakeIpRange6 = string.Empty,
                FakeIpFilterMode = string.Empty,
                FakeIpTtl = 0,
                FakeIpFilter = [],
                FallbackFilter = new DnsFallbackFilterRuntimeConfig { GeoIp = false, GeoIpCode = string.Empty, IpCidrs = [], Domains = [], GeoSites = [] },
            },
            Profile = new ProfileConfig { StoreSelected = false, StoreFakeIp = false },
            Tls = new TlsConfig
            {
                Certificate = string.Empty,
                PrivateKey = string.Empty,
                ClientAuthType = string.Empty,
                ClientAuthCert = string.Empty,
                EchKey = string.Empty,
                CustomTrustCertificates = [],
            },
            Sniffer = new SnifferConfig
            {
                Enable = false,
                OverrideDestination = false,
                ForceDnsMapping = false,
                ParsePureIp = false,
                Sniffing = [],
                Sniff = new Dictionary<string, SnifferSectionConfig>(),
                ForceDomain = [],
                SkipSrcAddress = [],
                SkipDstAddress = [],
                SkipDomain = [],
                PortWhitelist = [],
            },
            Users = [],
            Hosts = new HostMappingsConfig { Entries = new Dictionary<string, HostMappingEntry>(StringComparer.OrdinalIgnoreCase) },
            Proxies = new ProxyCatalogConfig
            {
                Definitions = new Dictionary<string, ProxyDefinitionConfig>(StringComparer.OrdinalIgnoreCase)
                {
                    ["DIRECT"] = new()
                    {
                        Name = "DIRECT",
                        Kind = "direct",
                        DialerProxy = null,
                        RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
                        IsBuiltin = true,
                        IsProxyGroup = false,
                    },
                },
                Providers = new Dictionary<string, ProxyProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
                Groups = new Dictionary<string, ProxyGroupDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
                OrderedProxyNames = ["DIRECT"],
                AllProxyNames = ["DIRECT"],
                AllProviderNames = [],
                HasGlobalGroup = false,
            },
            Rules = new RuleCatalogConfig
            {
                Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
                SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new ParsedRuleConfig
                    {
                        RawText = "MATCH,DIRECT",
                        Index = 0,
                        FormatScope = "top-level",
                        Type = "MATCH",
                        Payload = string.Empty,
                        Target = "DIRECT",
                        Parameters = [],
                        TargetKind = "adapter",
                        ReferencedRuleProviders = [],
                        IsTopLevelWrapped = false,
                    },
                ],
            },
            Listeners = new ListenerCatalogConfig
            {
                Definitions = new Dictionary<string, ListenerDefinitionConfig>(StringComparer.OrdinalIgnoreCase)
                {
                    ["mixed-main"] = new()
                    {
                        Name = "mixed-main",
                        Type = "mixed",
                        Listen = "127.0.0.1:7890",
                        RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
                    },
                },
            },
            Deferred = new DeferredConfigCollections
            {
                Hosts = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
                Tunnels = [],
                ProxyProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase),
                RuleProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase),
                Proxies = [],
                ProxyGroups = [],
                Rules = ["MATCH,DIRECT"],
                SubRules = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase),
                Listeners = [],
            },
        };
    }

    private sealed class TestLogger : IMihiraLogger
    {
        public void Trace(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Debug(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Information(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Warning(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Error(string message, Exception? exception = null, IReadOnlyDictionary<string, object?>? fields = null) { }
    }
}
