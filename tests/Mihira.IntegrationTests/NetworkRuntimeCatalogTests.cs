using Mihira.Config.Models.Runtime;
using Mihira.Network.Building;
using Mihira.Rules.Models;
using Mihira.Rules.Runtime;

namespace Mihira.IntegrationTests;

public sealed class NetworkRuntimeCatalogTests
{
    [Xunit.Fact]
    public void NetworkCatalog_Should_Bridge_Config_And_Rules()
    {
        var config = new MihomoConfigModel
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
                Enable = true,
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
                Definitions = new Dictionary<string, ProxyDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
                Providers = new Dictionary<string, ProxyProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
                Groups = new Dictionary<string, ProxyGroupDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
                OrderedProxyNames = [],
                AllProxyNames = [],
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
                Definitions = new Dictionary<string, ListenerDefinitionConfig>(StringComparer.OrdinalIgnoreCase)
                {
                    ["mixed-main"] = new()
                    {
                        Name = "mixed-main",
                        Type = "mixed",
                        Listen = "0.0.0.0:7890",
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
                Rules = [],
                SubRules = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase),
                Listeners = [],
            },
        };

        var rules = new RuleRuntimeCatalog
        {
            Providers = new RuleProviderRuntimeCatalog
            {
                Providers = new Dictionary<string, RuleProviderRuntimeNode>(StringComparer.OrdinalIgnoreCase),
            },
            SubRules = new Dictionary<string, IReadOnlyList<RuleNode>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules = [],
        };

        var wrappers = new RuleWrapperCatalog
        {
            SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules = [],
        };

        var network = MihomoNetworkRuntimeCatalogBuilder.Build(config, rules, wrappers);

        Assert.True(network.Dispatch.SniffingEnabled);
        Assert.True(network.Dispatch.DnsEnabled);
        Assert.Equal("rule", network.Dispatch.Mode);
        Assert.Contains("mixed-main", network.Listeners.Definitions.Keys);
        Assert.True(network.Lifecycle.SupportsHotReload);
        Assert.True(network.Tunnel.UpdatePlan.SupportsRuleHotSwap);
        Assert.Equal(TunnelModeRuntime.Rule, network.Tunnel.Mode);
        Assert.Contains("HTTP", network.Listeners.RecreatePlan.RecreateOrder);
        Assert.Equal(64, network.Tunnel.QueuePlan.TcpQueueCapacity);
        Assert.True(network.Tunnel.QueuePlan.UsesHashedUdpWorkerDispatch);
        Assert.True(network.Tunnel.CallbackPlan.HasRuleUpdateCallback);
        Assert.True(network.Dispatch.ExecutionPlan.UsesSnifferDispatcher);
        Assert.True(network.Dispatch.ExecutionPlan.SupportsDnsDialer);
        Assert.True(network.Listeners.InboundListen.UsesPreResolveValidation);
        Assert.True(network.Listeners.InboundListen.SupportsTfo);
        Assert.True(network.Listeners.TunnelListener.ValidatesTargetAddress);
        Assert.True(network.Listeners.TunnelListener.InjectsSpecialProxyAddition);
        Assert.True(network.Listeners.TunnelListener.UsesBackgroundAcceptLoop);
        Assert.Equal(1, network.Listeners.State.ActiveListenerCount);
        Assert.Equal("*", network.Listeners.State.CurrentBindAddress);
        Assert.False(network.Listeners.State.CurrentAllowLan);
        Assert.Equal(0, network.Listeners.State.ReloadGeneration);
        Assert.Equal(0, network.Listeners.State.RecreateGeneration);
        Assert.True(network.Dependencies.Nat.Enabled);
        Assert.True(network.Dependencies.DnsDialer.Enabled);
        Assert.Equal("strict", network.Dependencies.ProcessLookup.Mode);
        Assert.True(network.Dependencies.SnifferDispatcher.Enabled);
        Assert.Equal(TunnelStatusRuntime.Running, network.Tunnel.State.CurrentStatus);
        Assert.Equal(TunnelModeRuntime.Rule, network.Tunnel.State.CurrentMode);
        Assert.Equal(0, network.Tunnel.State.ReloadGeneration);
        Assert.Equal(0, network.Tunnel.State.RuleHotSwapCount);
        Assert.Equal(0, network.Tunnel.State.ProxyHotSwapCount);
        Assert.Equal(0, network.Tunnel.State.ListenerHotSwapCount);
    }
}
