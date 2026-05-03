using Mihira.Config.Models.Runtime;
using Mihira.Core.Config;
using Mihira.Core.Logging;

namespace Mihira.IntegrationTests;

public sealed class HostDiagnosticsCliTests
{
    [Xunit.Fact]
    public void Program_Should_Parse_Diagnostics_Print_Mode()
    {
        Assert.Equal("Text", InvokeParseDiagnosticsPrintMode(["--print-diagnostics"]).ToString());
        Assert.Equal("Text", InvokeParseDiagnosticsPrintMode(["--print-diagnostics-text"]).ToString());
        Assert.Equal("Json", InvokeParseDiagnosticsPrintMode(["--print-diagnostics-json"]).ToString());
        Assert.Equal("None", InvokeParseDiagnosticsPrintMode(["--config", "a.yaml"]).ToString());
    }

    [Xunit.Fact]
    public void Program_Should_Render_Diagnostics_Snapshot_As_Text_And_Json()
    {
        var snapshot = CreateSnapshot();

        var text = InvokeRenderDiagnosticsSnapshot(snapshot, "Text");
        var json = InvokeRenderDiagnosticsSnapshot(snapshot, "Json");

        Assert.Contains("phase=Running", text);
        Assert.Contains("health=Healthy", text);
        Assert.Contains("\"Overview\"", json);
        Assert.Contains("\"Phase\": \"Running\"", json);
        Assert.Contains("\"HealthLevel\": \"Healthy\"", json);
    }

    private static object InvokeParseDiagnosticsPrintMode(string[] args)
    {
        var method = typeof(Mihira.Host.Program).GetMethod("ParseDiagnosticsPrintMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        return method!.Invoke(null, [args])!;
    }

    private static string InvokeRenderDiagnosticsSnapshot(Mihira.Host.HostRuntimeDiagnosticsSnapshot snapshot, string modeName)
    {
        var modeType = typeof(Mihira.Host.Program).Assembly.GetType("Mihira.Host.HostDiagnosticsPrintMode")!;
        var mode = Enum.Parse(modeType, modeName);
        var method = typeof(Mihira.Host.Program).GetMethod("RenderDiagnosticsSnapshot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        return (string)method!.Invoke(null, [snapshot, mode])!;
    }

    private static Mihira.Host.HostRuntimeDiagnosticsSnapshot CreateSnapshot()
    {
        var logger = new TestLogger();
        var runtime = Mihira.Host.HostRuntimeBootstrap.CreateDefault(logger);
        var summary = new Mihira.Host.HostRuntimeSummary
        {
            IsConfigDriven = true,
            RuleTopLevelCount = 2,
            RuleSubRuleSetCount = 1,
            ProtocolOutboundCount = 3,
            ProtocolGroupCount = 1,
            ListenerCount = 1,
            RuleEngineType = "DefaultRuleEngine",
            DispatcherType = "RuleDrivenNetworkDispatcher",
            ProtocolFactoryType = "DefaultProtocolFactory",
            GroupSelectorType = "DefaultProtocolGroupSelector",
            ForwarderType = "BidirectionalStreamForwarder",
            EventSinkType = "LoggerRuntimeEventSink",
        };

        return Mihira.Host.HostRuntimeDiagnostics.CreateSnapshot(
            runtime,
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Running,
                Generation = 1,
                UpdatedAt = DateTimeOffset.Parse("2026-05-02T08:00:00+08:00"),
                Reason = "host-running",
                Summary = summary,
            },
            new Mihira.Host.HostRuntimeActivation
            {
                Generation = 1,
                ActivatedAt = DateTimeOffset.Parse("2026-05-02T07:59:00+08:00"),
                LoadedAt = DateTimeOffset.Parse("2026-05-02T07:58:00+08:00"),
                Composition = runtime,
                Summary = summary,
            },
            new Mihira.Host.HostLoadedConfig
            {
                Path = "/tmp/mihira.yaml",
                Snapshot = new TestConfigSnapshot
                {
                    RawText = "mixed-port: 7890",
                    Format = "yaml",
                    LoadedAt = DateTimeOffset.Parse("2026-05-02T07:58:00+08:00"),
                },
                Config = CreateConfig(),
            });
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

    private sealed class TestConfigSnapshot : IConfigSnapshot
    {
        public required string RawText { get; init; }
        public required string Format { get; init; }
        public required DateTimeOffset LoadedAt { get; init; }
    }
}

