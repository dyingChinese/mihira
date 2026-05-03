using Mihira.Config.Models.Runtime;
using Mihira.Core.Logging;

namespace Mihira.IntegrationTests;

public sealed class HostRuntimeDiagnosticsTests
{
    [Xunit.Fact]
    public void Diagnostics_Should_Create_Summary_For_Default_Runtime()
    {
        var composition = Mihira.Host.HostRuntimeBootstrap.CreateDefault(new TestLogger());
        var summary = Mihira.Host.HostRuntimeDiagnostics.CreateSummary(composition);

        Assert.False(summary.IsConfigDriven);
        Assert.Equal(1, summary.RuleTopLevelCount);
        Assert.Equal(1, summary.ProtocolOutboundCount);
        Assert.Equal(0, summary.ProtocolGroupCount);
        Assert.Equal(0, summary.ListenerCount);
        Assert.Equal("DefaultRuleEngine", summary.RuleEngineType);
        Assert.Equal("RuleDrivenNetworkDispatcher", summary.DispatcherType);
    }

    [Xunit.Fact]
    public void Diagnostics_Should_Create_Summary_For_Config_Driven_Runtime()
    {
        var composition = Mihira.Host.HostRuntimeBootstrap.CreateFromConfig(CreateConfig(), new TestLogger());
        var summary = Mihira.Host.HostRuntimeDiagnostics.CreateSummary(composition);

        Assert.True(summary.IsConfigDriven);
        Assert.True(summary.RuleTopLevelCount >= 1);
        Assert.True(summary.ProtocolOutboundCount >= 1);
        Assert.Equal(1, summary.ListenerCount);
        Assert.Equal("DefaultProtocolFactory", summary.ProtocolFactoryType);
        Assert.Equal("LoggerRuntimeEventSink", summary.EventSinkType);
    }

    [Xunit.Fact]
    public void Diagnostics_Should_Convert_Summary_To_Log_Fields()
    {
        var fields = Mihira.Host.HostRuntimeDiagnostics.ToLogFields(
            new Mihira.Host.HostRuntimeSummary
            {
                IsConfigDriven = true,
                RuleTopLevelCount = 3,
                RuleSubRuleSetCount = 1,
                ProtocolOutboundCount = 4,
                ProtocolGroupCount = 2,
                ListenerCount = 1,
                RuleEngineType = "DefaultRuleEngine",
                DispatcherType = "RuleDrivenNetworkDispatcher",
                ProtocolFactoryType = "DefaultProtocolFactory",
                GroupSelectorType = "DefaultProtocolGroupSelector",
                ForwarderType = "BidirectionalStreamForwarder",
                EventSinkType = "LoggerRuntimeEventSink",
            });

        Assert.Equal(true, fields["isConfigDriven"]);
        Assert.Equal(3, fields["ruleTopLevelCount"]);
        Assert.Equal(4, fields["protocolOutboundCount"]);
        Assert.Equal("DefaultRuleEngine", fields["ruleEngine"]);
        Assert.Equal("LoggerRuntimeEventSink", fields["eventSink"]);
    }

    [Xunit.Fact]
    public void Diagnostics_Should_Convert_State_To_Log_Fields()
    {
        var fields = Mihira.Host.HostRuntimeDiagnostics.ToLogFields(
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Running,
                Generation = 2,
                UpdatedAt = DateTimeOffset.Parse("2026-05-01T08:00:00+08:00"),
                Reason = "host-running",
                Summary = new Mihira.Host.HostRuntimeSummary
                {
                    IsConfigDriven = true,
                    RuleTopLevelCount = 3,
                    RuleSubRuleSetCount = 1,
                    ProtocolOutboundCount = 4,
                    ProtocolGroupCount = 2,
                    ListenerCount = 1,
                    RuleEngineType = "DefaultRuleEngine",
                    DispatcherType = "RuleDrivenNetworkDispatcher",
                    ProtocolFactoryType = "DefaultProtocolFactory",
                    GroupSelectorType = "DefaultProtocolGroupSelector",
                    ForwarderType = "BidirectionalStreamForwarder",
                    EventSinkType = "LoggerRuntimeEventSink",
                },
            });

        Assert.Equal("Running", fields["runtimePhase"]);
        Assert.Equal(2L, fields["runtimeGeneration"]);
        Assert.Equal("host-running", fields["runtimeReason"]);
        Assert.Equal(4, fields["protocolOutboundCount"]);
    }

    [Xunit.Fact]
    public void Diagnostics_Should_Create_And_Convert_Diagnostics_Snapshot()
    {
        var logger = new TestLogger();
        var runtime = Mihira.Host.HostRuntimeBootstrap.CreateDefault(logger);
        var activation = new Mihira.Host.HostRuntimeActivation
        {
            Generation = 5,
            ActivatedAt = DateTimeOffset.Parse("2026-05-01T08:30:00+08:00"),
            LoadedAt = DateTimeOffset.Parse("2026-05-01T08:29:00+08:00"),
            Composition = runtime,
            Summary = Mihira.Host.HostRuntimeDiagnostics.CreateSummary(runtime),
        };
        var state = new Mihira.Host.HostRuntimeStateSnapshot
        {
            Phase = Mihira.Host.HostRuntimePhase.Running,
            Generation = 5,
            UpdatedAt = DateTimeOffset.Parse("2026-05-01T08:31:00+08:00"),
            Reason = "host-running",
            Summary = activation.Summary,
        };

        var snapshot = Mihira.Host.HostRuntimeDiagnostics.CreateSnapshot(
            runtime,
            state,
            activation,
            new Mihira.Host.HostLoadedConfig
            {
                Path = "/tmp/mihira.yaml",
                Snapshot = new TestConfigSnapshot
                {
                    RawText = "mixed-port: 7890",
                    Format = "yaml",
                    LoadedAt = DateTimeOffset.Parse("2026-05-01T08:29:00+08:00"),
                },
                Config = CreateConfig(),
            },
            new Mihira.Host.HostHttpRuntimeStatusSnapshot
            {
                Phase = Mihira.Host.HostHttpRuntimePhase.Running,
                AcceptorName = "http-listener:http://127.0.0.1:9090/",
                ListenerName = "127.0.0.1:9090",
                LastError = null,
                IsDraining = false,
                RestartCount = 0,
                LastRestartAttemptedAt = null,
                LastRestartCompletedAt = null,
                LastRestartSucceeded = null,
                LastRestartMessage = null,
                LastBindingMutationAttemptedAt = null,
                LastBindingMutationCompletedAt = null,
                LastBindingMutationSucceeded = null,
                LastBindingMutationRolledBack = false,
                LastBindingMutationMessage = null,
            });

        var fields = Mihira.Host.HostRuntimeDiagnostics.ToLogFields(snapshot);

        Assert.Equal(Mihira.Host.HostRuntimeHealthLevel.Healthy, snapshot.Health.Level);
        Assert.Equal(5L, snapshot.Activation!.Generation);
        Assert.Equal("/tmp/mihira.yaml", snapshot.Config!.Path);
        Assert.Equal("Running", fields["runtimePhase"]);
        Assert.Equal("Healthy", fields["healthLevel"]);
        Assert.Equal(5L, fields["activationGeneration"]);
        Assert.Equal("/tmp/mihira.yaml", fields["configPath"]);
        Assert.Equal("yaml", fields["configFormat"]);
        Assert.Equal("Running", fields["httpRuntimePhase"]);
        Assert.Equal(false, fields["httpRuntimeIsDraining"]);
    }

    [Xunit.Fact]
    public void Diagnostics_Snapshot_Should_Couple_Http_Runtime_Into_Health()
    {
        var logger = new TestLogger();
        var runtime = Mihira.Host.HostRuntimeBootstrap.CreateDefault(logger);
        var summary = Mihira.Host.HostRuntimeDiagnostics.CreateSummary(runtime);
        var snapshot = Mihira.Host.HostRuntimeDiagnostics.CreateSnapshot(
            runtime,
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Running,
                Generation = 9,
                UpdatedAt = DateTimeOffset.Parse("2026-05-03T10:00:00+08:00"),
                Reason = "host-running",
                Summary = summary,
            },
            new Mihira.Host.HostRuntimeActivation
            {
                Generation = 9,
                ActivatedAt = DateTimeOffset.Parse("2026-05-03T09:59:00+08:00"),
                LoadedAt = null,
                Composition = runtime,
                Summary = summary,
            },
            null,
            new Mihira.Host.HostHttpRuntimeStatusSnapshot
            {
                Phase = Mihira.Host.HostHttpRuntimePhase.Faulted,
                AcceptorName = "http-listener:http://127.0.0.1:9090/",
                ListenerName = "127.0.0.1:9090",
                LastError = "accept-failed: boom",
                IsDraining = false,
                RestartCount = 0,
                LastRestartAttemptedAt = null,
                LastRestartCompletedAt = null,
                LastRestartSucceeded = null,
                LastRestartMessage = null,
                LastBindingMutationAttemptedAt = null,
                LastBindingMutationCompletedAt = null,
                LastBindingMutationSucceeded = null,
                LastBindingMutationRolledBack = false,
                LastBindingMutationMessage = null,
            });

        Assert.Equal(Mihira.Host.HostRuntimeHealthLevel.Unhealthy, snapshot.Health.Level);
        Assert.False(snapshot.Health.IsHealthy);
        Assert.False(snapshot.Health.IsReady);
        Assert.Contains("accept-failed: boom", snapshot.Health.Reason);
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

    private sealed class TestConfigSnapshot : Mihira.Core.Config.IConfigSnapshot
    {
        public required string RawText { get; init; }
        public required string Format { get; init; }
        public required DateTimeOffset LoadedAt { get; init; }
    }
}
