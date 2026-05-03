using Mihira.Config.Models.Runtime;

namespace Mihira.IntegrationTests;

public sealed class HostControlPlaneBindingTests
{
    [Xunit.Fact]
    public void BindingResolver_Should_Parse_Cli_InMemory_And_Http_Options()
    {
        var inMemory = Mihira.Host.HostControlPlaneBindingResolver.Resolve(
            ["--control-plane-in-memory"],
            loadedConfig: null);

        var httpRuntime = Mihira.Host.HostControlPlaneBindingResolver.Resolve(
            ["--control-plane-http", "--control-plane-bind", "0.0.0.0", "--control-plane-port", "9091"],
            loadedConfig: null);
        var httpPlaceholder = Mihira.Host.HostControlPlaneBindingResolver.Resolve(
            ["--control-plane-http-placeholder"],
            loadedConfig: null);

        Assert.True(inMemory.Enabled);
        Assert.Equal(Mihira.Host.HostControlPlaneListenerKind.InMemory, inMemory.ListenerKind);
        Assert.Equal("cli", inMemory.Source);

        Assert.True(httpRuntime.Enabled);
        Assert.Equal(Mihira.Host.HostControlPlaneListenerKind.HttpRuntime, httpRuntime.ListenerKind);
        Assert.Equal("0.0.0.0", httpRuntime.BindAddress);
        Assert.Equal(9091, httpRuntime.Port);
        Assert.Equal("cli", httpRuntime.Source);

        Assert.True(httpPlaceholder.Enabled);
        Assert.Equal(Mihira.Host.HostControlPlaneListenerKind.HttpPlaceholder, httpPlaceholder.ListenerKind);
    }

    [Xunit.Fact]
    public void BindingResolver_Should_Parse_Config_External_Controller()
    {
        var loadedConfig = new Mihira.Host.HostLoadedConfig
        {
            Path = "/tmp/mihira.yaml",
            Snapshot = new TestConfigSnapshot
            {
                RawText = "external-controller: 127.0.0.1:9090",
                Format = "yaml",
                LoadedAt = DateTimeOffset.Parse("2026-05-02T16:00:00+08:00"),
            },
            Config = CreateConfig("127.0.0.1:9090"),
        };

        var options = Mihira.Host.HostControlPlaneBindingResolver.Resolve([], loadedConfig);

        Assert.True(options.Enabled);
        Assert.Equal(Mihira.Host.HostControlPlaneListenerKind.HttpRuntime, options.ListenerKind);
        Assert.Equal("127.0.0.1", options.BindAddress);
        Assert.Equal(9090, options.Port);
        Assert.Equal("config", options.Source);
    }

    [Xunit.Fact]
    public void BindingResolver_Should_Allow_Disabling_Control_Plane()
    {
        var options = Mihira.Host.HostControlPlaneBindingResolver.Resolve(
            ["--disable-control-plane", "--control-plane-http"],
            loadedConfig: null);

        Assert.False(options.Enabled);
        Assert.Equal(Mihira.Host.HostControlPlaneListenerKind.None, options.ListenerKind);
        Assert.Equal("cli", options.Source);
    }

    [Xunit.Fact]
    public void ListenerFactory_Should_Create_Expected_Listener_Types()
    {
        var inMemory = Mihira.Host.HostControlPlaneListenerFactory.CreateListeners(
            new Mihira.Host.HostControlPlaneBindingOptions
            {
                Enabled = true,
                ListenerKind = Mihira.Host.HostControlPlaneListenerKind.InMemory,
                BindAddress = "in-memory",
                Port = null,
                Source = "test",
            });

        var http = Mihira.Host.HostControlPlaneListenerFactory.CreateListeners(
            new Mihira.Host.HostControlPlaneBindingOptions
            {
                Enabled = true,
                ListenerKind = Mihira.Host.HostControlPlaneListenerKind.HttpRuntime,
                BindAddress = "127.0.0.1",
                Port = 9090,
                Source = "test",
            });

        Assert.Single(inMemory);
        Assert.Equal("InMemoryHostControlPlaneListener", inMemory[0].GetType().Name);

        Assert.Single(http);
        Assert.Equal("HostHttpControlPlaneListener", http[0].GetType().Name);
    }

    [Xunit.Fact]
    public void BindingValidator_Should_Reject_Invalid_Http_Runtime_Port()
    {
        var validation = Mihira.Host.HostControlPlaneBindingValidator.Validate(
            new Mihira.Host.HostControlPlaneBindingOptions
            {
                Enabled = true,
                ListenerKind = Mihira.Host.HostControlPlaneListenerKind.HttpRuntime,
                BindAddress = "127.0.0.1",
                Port = 70000,
                Source = "test",
            });

        Assert.False(validation.IsValid);
        Assert.Contains("valid port", validation.Reason);
    }

    private static MihomoConfigModel CreateConfig(string externalController)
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
                ExternalController = externalController,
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
                Rules = ["MATCH,DIRECT"],
                SubRules = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase),
                Listeners = [],
            },
        };
    }

    private sealed class TestConfigSnapshot : Mihira.Core.Config.IConfigSnapshot
    {
        public required string RawText { get; init; }
        public required string Format { get; init; }
        public required DateTimeOffset LoadedAt { get; init; }
    }
}
