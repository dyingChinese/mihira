using Mihira.Config.Models.Runtime;
using Mihira.Network.Models;
using Mihira.Protocols.Building;
using Mihira.Protocols.Models;
using Mihira.Rules.Models;
using Mihira.Rules.Runtime;

namespace Mihira.IntegrationTests;

public sealed class ProtocolRuntimeCatalogTests
{
    [Xunit.Fact]
    public void ProtocolCatalog_Should_Bridge_ProxyCatalog_Into_Outbounds_And_Groups()
    {
        var config = CreateConfig();
        var network = CreateNetwork();

        var protocols = MihomoProtocolRuntimeCatalogBuilder.Build(
            config, 
            network.Dispatch.ExecutionPlan.SupportsDnsDialer,
            network.Dispatch.ExecutionPlan.UsesNatTable);

        Assert.Contains("proxy-a", protocols.Outbounds.Keys);
        Assert.Contains("DIRECT", protocols.Outbounds.Keys);
        Assert.Contains("group-a", protocols.Groups.Keys);
        Assert.True(protocols.SelectionPlan.SupportsBuiltinOutbounds);
        Assert.True(protocols.SelectionPlan.SupportsProxyGroups);
        Assert.True(protocols.SelectionPlan.SupportsDialerProxyChain);

        var outbound = Assert.IsType<RemoteEndpointProtocolNode>(protocols.Outbounds["proxy-a"]);
        Assert.Equal("socks5", outbound.Descriptor.Type);
        Assert.Equal("dialer-a", outbound.Descriptor.Options["dialer-proxy"]);
        Assert.True(outbound.InstantiationPlan.RequiresFactory);
        Assert.True(outbound.InstantiationPlan.RequiresDialerProxyChain);
        Assert.Equal("example.com", outbound.Server);
        Assert.Equal(1080, outbound.Port);
        Assert.Equal(ProtocolFamily.Socks, outbound.Family);
        Assert.True(outbound.EndpointPlan.UsesRemoteHostPort);
        Assert.False(outbound.EndpointPlan.RequiresAuthentication);
        Assert.Equal(ProtocolTransportKind.Tcp, outbound.EndpointPlan.TransportKind);
        Assert.Equal(ProtocolAuthenticationKind.None, outbound.EndpointPlan.AuthenticationKind);
        Assert.Equal(ProtocolSecurityKind.None, outbound.EndpointPlan.SecurityKind);

        var builtin = Assert.IsType<BuiltinProtocolNode>(protocols.Outbounds["DIRECT"]);
        Assert.True(builtin.IsBuiltin);
        Assert.True(builtin.InstantiationPlan.IsTerminalBuiltin);
        Assert.False(builtin.InstantiationPlan.RequiresFactory);
        Assert.Equal(BuiltinProtocolBehavior.Direct, builtin.Behavior);
        Assert.True(protocols.ExecutionPlan.SupportsConnectContextBridge);
        Assert.True(protocols.ExecutionPlan.SupportsConnectResult);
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
                        IsBuiltin = true,
                        IsProxyGroup = false,
                        DialerProxy = null,
                        RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["name"] = "DIRECT",
                            ["type"] = "direct",
                        },
                    },
                    ["proxy-a"] = new()
                    {
                        Name = "proxy-a",
                        Kind = "socks5",
                        IsBuiltin = false,
                        IsProxyGroup = false,
                        DialerProxy = "dialer-a",
                        RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["name"] = "proxy-a",
                            ["type"] = "socks5",
                            ["server"] = "example.com",
                            ["port"] = 1080,
                            ["dialer-proxy"] = "dialer-a",
                        },
                    },
                },
                Providers = new Dictionary<string, ProxyProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
                Groups = new Dictionary<string, ProxyGroupDefinitionConfig>(StringComparer.OrdinalIgnoreCase)
                {
                    ["group-a"] = new()
                    {
                        Name = "group-a",
                        Type = "select",
                        Proxies = ["proxy-a"],
                        Use = [],
                        Url = string.Empty,
                        IntervalSeconds = 0,
                        Timeout = 0,
                        MaxFailedTimes = 0,
                        Lazy = true,
                        DisableUdp = false,
                        Filter = string.Empty,
                        ExcludeFilter = string.Empty,
                        ExcludeType = string.Empty,
                        ExpectedStatus = string.Empty,
                        IncludeAll = false,
                        IncludeAllProxies = false,
                        IncludeAllProviders = false,
                        Hidden = false,
                        Icon = string.Empty,
                        FilterExpressions = [],
                        ExcludeFilterExpressions = [],
                        EffectiveUrl = string.Empty,
                        EffectiveIntervalSeconds = 0,
                        EffectiveExpectedStatus = "*",
                        EffectiveUseProviders = [],
                        EffectiveProxies = ["proxy-a"],
                        RegistersHealthCheckToProviders = false,
                        ProviderHealthCheckRegistration = null,
                        RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
                    },
                },
                OrderedProxyNames = ["DIRECT", "proxy-a", "group-a"],
                AllProxyNames = ["proxy-a"],
                AllProviderNames = [],
                HasGlobalGroup = false,
            },
            Rules = new RuleCatalogConfig
            {
                Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
                SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules = [],
            },
            Listeners = new ListenerCatalogConfig
            {
                Definitions = new Dictionary<string, ListenerDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            },
            Deferred = new DeferredConfigCollections
            {
                Hosts = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
                Tunnels = [],
                ProxyProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase),
                RuleProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase),
                Proxies = [],
                ProxyGroups = [],
                Rules = [],
                SubRules = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase),
                Listeners = [],
            },
        };
    }

    private static NetworkRuntimeCatalog CreateNetwork()
    {
        return new NetworkRuntimeCatalog
        {
            Listeners = new ListenerRuntimeCatalog
            {
                Definitions = new Dictionary<string, ListenerRuntimeNode>(StringComparer.OrdinalIgnoreCase),
                RecreatePlan = new ListenerRecreatePlan
                {
                    AllowLan = false,
                    BindAddress = "*",
                    RecreateOrder = [],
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
                TopLevelRules = [],
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                RuleProviders = new Dictionary<string, RuleProviderRuntimeNode>(StringComparer.OrdinalIgnoreCase),
                Proxies = new Dictionary<string, ProxyDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
                ProxyProviders = new Dictionary<string, ProxyProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
                Status = TunnelStatusRuntime.Running,
                Mode = TunnelModeRuntime.Rule,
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
                SniffingEnabled = true,
                DnsEnabled = true,
                Mode = "rule",
                ExecutionPlan = new DispatchExecutionPlan
                {
                    UsesSnifferDispatcher = true,
                    UsesNatTable = true,
                    SupportsProcessLookupMode = true,
                    SupportsDnsDialer = true,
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
                    Enabled = true,
                    UsesResolverService = true,
                    SupportsDirectNameServerPolicy = false,
                },
                ProcessLookup = new ProcessLookupPlan
                {
                    Enabled = true,
                    Mode = "strict",
                    SupportsStrictMode = true,
                },
                SnifferDispatcher = new SnifferDispatcherPlan
                {
                    Enabled = true,
                    SupportsOverrideDestination = false,
                    SupportsForceDnsMapping = false,
                    SupportsParsePureIp = false,
                },
            },
        };
    }
}
