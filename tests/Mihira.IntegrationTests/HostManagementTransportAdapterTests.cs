using Mihira.Config.Models.Runtime;
using Mihira.Core.Config;
using Mihira.Core.Logging;
using Mihira.Core.Modularity;

namespace Mihira.IntegrationTests;

public sealed class HostManagementTransportAdapterTests
{
    [Xunit.Fact]
    public void ManagementRouteMapper_Should_Map_Core_Api_Paths()
    {
        Assert.True(Mihira.Host.HostManagementRouteMapper.TryMap(
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/runtime" },
            out var runtimeRequest));
        Assert.Equal(Mihira.Host.HostManagementOperation.RuntimeInfo, runtimeRequest!.Operation);

        Assert.True(Mihira.Host.HostManagementRouteMapper.TryMap(
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/config" },
            out var configRequest));
        Assert.Equal(Mihira.Host.HostManagementOperation.ConfigMetadata, configRequest!.Operation);

        Assert.True(Mihira.Host.HostManagementRouteMapper.TryMap(
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/modules" },
            out var modulesRequest));
        Assert.Equal(Mihira.Host.HostManagementOperation.ModuleStatus, modulesRequest!.Operation);

        Assert.True(Mihira.Host.HostManagementRouteMapper.TryMap(
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/reload" },
            out var reloadRequest));
        Assert.Equal(Mihira.Host.HostManagementOperation.ReloadTrigger, reloadRequest!.Operation);

        Assert.True(Mihira.Host.HostManagementRouteMapper.TryMap(
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/http-runtime" },
            out var httpRuntimeRequest));
        Assert.Equal(Mihira.Host.HostManagementOperation.HttpRuntimeStatus, httpRuntimeRequest!.Operation);

        Assert.True(Mihira.Host.HostManagementRouteMapper.TryMap(
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/http-runtime/binding" },
            out var httpRuntimeBindingRequest));
        Assert.Equal(Mihira.Host.HostManagementOperation.HttpRuntimeBinding, httpRuntimeBindingRequest!.Operation);

        Assert.True(Mihira.Host.HostManagementRouteMapper.TryMap(
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/http-runtime/restart" },
            out var httpRuntimeRestartRequest));
        Assert.Equal(Mihira.Host.HostManagementOperation.HttpRuntimeRestart, httpRuntimeRestartRequest!.Operation);

        Assert.True(Mihira.Host.HostManagementRouteMapper.TryMap(
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/http-runtime/binding/update?bind=0.0.0.0&port=9091" },
            out var httpRuntimeBindingUpdateRequest));
        Assert.Equal(Mihira.Host.HostManagementOperation.HttpRuntimeBindingUpdate, httpRuntimeBindingUpdateRequest!.Operation);
        Assert.Equal("0.0.0.0", httpRuntimeBindingUpdateRequest.BindAddress);
        Assert.Equal(9091, httpRuntimeBindingUpdateRequest.Port);

        Assert.True(Mihira.Host.HostManagementRouteMapper.TryMap(
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/http-runtime/binding/update/?bind=0.0.0.0&port=9091" },
            out var httpRuntimeBindingUpdateTrailingSlashRequest));
        Assert.Equal(Mihira.Host.HostManagementOperation.HttpRuntimeBindingUpdate, httpRuntimeBindingUpdateTrailingSlashRequest!.Operation);
    }

    [Xunit.Fact]
    public void ManagementTransportAdapter_Should_Return_Runtime_And_Config_Responses()
    {
        var context = CreateContext();

        var runtime = Mihira.Host.HostManagementTransportAdapter.Handle(
            context,
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/runtime" });

        var config = Mihira.Host.HostManagementTransportAdapter.Handle(
            context,
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/config" });

        Assert.Equal(200, runtime.StatusCode);
        Assert.Contains("\"Overview\"", runtime.Body);

        Assert.Equal(200, config.StatusCode);
        Assert.Contains("\"Path\": \"/tmp/mihira.yaml\"", config.Body);
    }

    [Xunit.Fact]
    public void ManagementTransportAdapter_Should_Forward_Reload_Response()
    {
        var accepted = Mihira.Host.HostManagementTransportAdapter.Handle(
            CreateContext(() => new Mihira.Host.HostManagementReloadResult
            {
                Accepted = true,
                Message = "Reload triggered.",
                PreviousGeneration = 1,
                CurrentGeneration = 2,
            }),
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/reload" });

        var unavailable = Mihira.Host.HostManagementTransportAdapter.Handle(
            CreateContext(reloadAction: null),
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/reload" });

        Assert.Equal(202, accepted.StatusCode);
        Assert.Contains("\"Accepted\": true", accepted.Body);

        Assert.Equal(501, unavailable.StatusCode);
        Assert.Contains("\"Accepted\": false", unavailable.Body);
    }

    [Xunit.Fact]
    public void ManagementTransportAdapter_Should_Return_Http_Runtime_Status_Binding_And_Restart()
    {
        var status = Mihira.Host.HostManagementTransportAdapter.Handle(
            CreateContext(),
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/http-runtime" });

        var binding = Mihira.Host.HostManagementTransportAdapter.Handle(
            CreateContext(),
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/http-runtime/binding" });

        var restart = Mihira.Host.HostManagementTransportAdapter.Handle(
            CreateContext(
                httpRuntimeRestartAction: () => new Mihira.Host.HostManagementHttpRuntimeRestartResult
                {
                    Accepted = false,
                    Message = "HTTP runtime restart placeholder is not implemented yet.",
                    PreviousPhase = "Running",
                    CurrentPhase = "Running",
                }),
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/http-runtime/restart" });

        Assert.Equal(200, status.StatusCode);
        Assert.Contains("\"Phase\": \"Running\"", status.Body);

        Assert.Equal(200, binding.StatusCode);
        Assert.Contains("\"BindAddress\": \"127.0.0.1\"", binding.Body);

        Assert.Equal(409, restart.StatusCode);
        Assert.Contains("\"Accepted\": false", restart.Body);

        var restartAccepted = Mihira.Host.HostManagementTransportAdapter.Handle(
            CreateContext(
                httpRuntimeRestartAction: () => new Mihira.Host.HostManagementHttpRuntimeRestartResult
                {
                    Accepted = true,
                    Message = "HTTP runtime restarted.",
                    PreviousPhase = "Running",
                    CurrentPhase = "Running",
                }),
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/http-runtime/restart" });

        Assert.Equal(202, restartAccepted.StatusCode);
        Assert.Contains("\"Accepted\": true", restartAccepted.Body);

        var bindingUpdate = Mihira.Host.HostManagementTransportAdapter.Handle(
            CreateContext(
                httpRuntimeBindingMutationAction: (bind, port) => new Mihira.Host.HostManagementHttpRuntimeBindingMutationResult
                {
                    Accepted = true,
                    Message = "HTTP runtime binding updated and restart triggered.",
                    PreviousBindAddress = "127.0.0.1",
                    PreviousPort = 9090,
                    CurrentBindAddress = bind,
                    CurrentPort = port,
                    RuntimePhase = "Running",
                    RolledBack = false,
                }),
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/http-runtime/binding/update?bind=0.0.0.0&port=9091" });

        Assert.Equal(202, bindingUpdate.StatusCode);
        Assert.Contains("\"CurrentBindAddress\": \"0.0.0.0\"", bindingUpdate.Body);
        Assert.Contains("\"CurrentPort\": 9091", bindingUpdate.Body);
        Assert.Contains("\"RolledBack\": false", bindingUpdate.Body);
    }

    [Xunit.Fact]
    public void ManagementTransportAdapter_Should_Return_Not_Found_For_Unknown_Path()
    {
        var response = Mihira.Host.HostManagementTransportAdapter.Handle(
            CreateContext(),
            new Mihira.Host.HostManagementTransportRequest { Path = "/api/unknown" });

        Assert.Equal(404, response.StatusCode);
        Assert.Equal("text/plain; charset=utf-8", response.ContentType);
        Assert.Equal("Not Found", response.Body);
    }

    private static Mihira.Host.HostManagementContext CreateContext(
        Func<Mihira.Host.HostManagementReloadResult>? reloadAction = null,
        Func<Mihira.Host.HostManagementHttpRuntimeRestartResult>? httpRuntimeRestartAction = null,
        Func<string?, int?, Mihira.Host.HostManagementHttpRuntimeBindingMutationResult>? httpRuntimeBindingMutationAction = null)
    {
        return Mihira.Host.HostManagementContextBuilder.Build(
            CreateSnapshot(),
            [new TestModule("alpha", "1.0.0")],
            reloadAction,
            new Mihira.Host.HostControlPlaneBindingOptions
            {
                Enabled = true,
                ListenerKind = Mihira.Host.HostControlPlaneListenerKind.HttpRuntime,
                BindAddress = "127.0.0.1",
                Port = 9090,
                Source = "test",
            },
            httpRuntimeRestartAction,
            httpRuntimeBindingMutationAction);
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
                UpdatedAt = DateTimeOffset.Parse("2026-05-02T11:00:00+08:00"),
                Reason = "host-running",
                Summary = summary,
            },
            new Mihira.Host.HostRuntimeActivation
            {
                Generation = 1,
                ActivatedAt = DateTimeOffset.Parse("2026-05-02T10:59:00+08:00"),
                LoadedAt = DateTimeOffset.Parse("2026-05-02T10:58:00+08:00"),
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
                    LoadedAt = DateTimeOffset.Parse("2026-05-02T10:58:00+08:00"),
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

    private sealed class TestModule(string name, string version) : IModule
    {
        public string Name => name;
        public string Version => version;
        public ValueTask InitializeAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;
        public ValueTask StartAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;
        public ValueTask StopAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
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
