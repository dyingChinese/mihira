using Mihira.Config.Models.Runtime;
using Mihira.Core.Config;
using Mihira.Core.Logging;
using Mihira.Core.Modularity;

namespace Mihira.IntegrationTests;

public sealed class HostManagementApiHandlerTests
{
    [Xunit.Fact]
    public void ManagementApi_Should_Return_Runtime_Info_Response()
    {
        var response = Mihira.Host.HostManagementApiHandler.Handle(
            CreateContext(),
            new Mihira.Host.HostManagementRequest
            {
                Operation = Mihira.Host.HostManagementOperation.RuntimeInfo,
            });

        Assert.Equal(200, response.StatusCode);
        Assert.Equal("application/json; charset=utf-8", response.ContentType);
        Assert.Contains("\"Overview\"", response.Body);
        Assert.Contains("\"Phase\": \"Running\"", response.Body);
        Assert.Contains("\"HttpRuntime\"", response.Body);
        Assert.Contains("\"Acceptor\": \"http-listener:http://127.0.0.1:9090/\"", response.Body);
    }

    [Xunit.Fact]
    public void ManagementApi_Should_Return_Config_Metadata_Response()
    {
        var response = Mihira.Host.HostManagementApiHandler.Handle(
            CreateContext(),
            new Mihira.Host.HostManagementRequest
            {
                Operation = Mihira.Host.HostManagementOperation.ConfigMetadata,
            });

        Assert.Equal(200, response.StatusCode);
        Assert.Contains("\"Path\": \"/tmp/mihira.yaml\"", response.Body);
        Assert.Contains("\"Format\": \"yaml\"", response.Body);
    }

    [Xunit.Fact]
    public void ManagementApi_Should_Return_Module_Status_Response()
    {
        var response = Mihira.Host.HostManagementApiHandler.Handle(
            CreateContext(),
            new Mihira.Host.HostManagementRequest
            {
                Operation = Mihira.Host.HostManagementOperation.ModuleStatus,
            });

        Assert.Equal(200, response.StatusCode);
        Assert.Contains("\"Name\": \"alpha\"", response.Body);
        Assert.Contains("\"Version\": \"1.0.0\"", response.Body);
        Assert.Contains("\"Phase\": 0", response.Body);
    }

    [Xunit.Fact]
    public void ManagementApi_Should_Return_Http_Runtime_Status_Response()
    {
        var response = Mihira.Host.HostManagementApiHandler.Handle(
            CreateContext(),
            new Mihira.Host.HostManagementRequest
            {
                Operation = Mihira.Host.HostManagementOperation.HttpRuntimeStatus,
            });

        Assert.Equal(200, response.StatusCode);
        Assert.Contains("\"Phase\": \"Running\"", response.Body);
        Assert.Contains("\"Acceptor\": \"http-listener:http://127.0.0.1:9090/\"", response.Body);
        Assert.Contains("\"RestartCount\": 1", response.Body);
        Assert.Contains("\"LastRestartSucceeded\": true", response.Body);
    }

    [Xunit.Fact]
    public void ManagementApi_Should_Return_Http_Runtime_Binding_Response()
    {
        var response = Mihira.Host.HostManagementApiHandler.Handle(
            CreateContext(),
            new Mihira.Host.HostManagementRequest
            {
                Operation = Mihira.Host.HostManagementOperation.HttpRuntimeBinding,
            });

        Assert.Equal(200, response.StatusCode);
        Assert.Contains("\"ListenerKind\": 3", response.Body);
        Assert.Contains("\"BindAddress\": \"127.0.0.1\"", response.Body);
        Assert.Contains("\"Port\": 9090", response.Body);
    }

    [Xunit.Fact]
    public void ManagementApi_Should_Return_Not_Implemented_When_Reload_Is_Unavailable()
    {
        var response = Mihira.Host.HostManagementApiHandler.Handle(
            CreateContext(reloadAction: null),
            new Mihira.Host.HostManagementRequest
            {
                Operation = Mihira.Host.HostManagementOperation.ReloadTrigger,
            });

        Assert.Equal(501, response.StatusCode);
        Assert.Contains("\"Accepted\": false", response.Body);
    }

    [Xunit.Fact]
    public void ManagementApi_Should_Return_Accepted_When_Reload_Is_Triggered()
    {
        var response = Mihira.Host.HostManagementApiHandler.Handle(
            CreateContext(() => new Mihira.Host.HostManagementReloadResult
            {
                Accepted = true,
                Message = "Reload triggered.",
                PreviousGeneration = 1,
                CurrentGeneration = 2,
            }),
            new Mihira.Host.HostManagementRequest
            {
                Operation = Mihira.Host.HostManagementOperation.ReloadTrigger,
            });

        Assert.Equal(202, response.StatusCode);
        Assert.Contains("\"Accepted\": true", response.Body);
        Assert.Contains("\"PreviousGeneration\": 1", response.Body);
        Assert.Contains("\"CurrentGeneration\": 2", response.Body);
    }

    [Xunit.Fact]
    public void ManagementApi_Should_Return_Not_Implemented_When_Http_Runtime_Restart_Is_Unavailable()
    {
        var response = Mihira.Host.HostManagementApiHandler.Handle(
            CreateContext(httpRuntimeRestartAction: null),
            new Mihira.Host.HostManagementRequest
            {
                Operation = Mihira.Host.HostManagementOperation.HttpRuntimeRestart,
            });

        Assert.Equal(501, response.StatusCode);
        Assert.Contains("\"Accepted\": false", response.Body);
        Assert.Contains("not available", response.Body);
    }

    [Xunit.Fact]
    public void ManagementApi_Should_Return_Conflict_When_Http_Runtime_Restart_Placeholder_Rejects()
    {
        var response = Mihira.Host.HostManagementApiHandler.Handle(
            CreateContext(
                httpRuntimeRestartAction: () => new Mihira.Host.HostManagementHttpRuntimeRestartResult
                {
                    Accepted = false,
                    Message = "HTTP runtime restart placeholder is not implemented yet.",
                    PreviousPhase = "Running",
                    CurrentPhase = "Running",
                }),
            new Mihira.Host.HostManagementRequest
            {
                Operation = Mihira.Host.HostManagementOperation.HttpRuntimeRestart,
            });

        Assert.Equal(409, response.StatusCode);
        Assert.Contains("\"Accepted\": false", response.Body);
        Assert.Contains("\"PreviousPhase\": \"Running\"", response.Body);
    }

    [Xunit.Fact]
    public void ManagementApi_Should_Return_Accepted_When_Http_Runtime_Restart_Is_Triggered()
    {
        var response = Mihira.Host.HostManagementApiHandler.Handle(
            CreateContext(
                httpRuntimeRestartAction: () => new Mihira.Host.HostManagementHttpRuntimeRestartResult
                {
                    Accepted = true,
                    Message = "HTTP runtime restarted.",
                    PreviousPhase = "Running",
                    CurrentPhase = "Running",
                }),
            new Mihira.Host.HostManagementRequest
            {
                Operation = Mihira.Host.HostManagementOperation.HttpRuntimeRestart,
            });

        Assert.Equal(202, response.StatusCode);
        Assert.Contains("\"Accepted\": true", response.Body);
        Assert.Contains("\"Message\": \"HTTP runtime restarted.\"", response.Body);
    }

    [Xunit.Fact]
    public void ManagementApi_Should_Return_Accepted_When_Http_Runtime_Binding_Is_Updated()
    {
        var response = Mihira.Host.HostManagementApiHandler.Handle(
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
            new Mihira.Host.HostManagementRequest
            {
                Operation = Mihira.Host.HostManagementOperation.HttpRuntimeBindingUpdate,
                BindAddress = "0.0.0.0",
                Port = 9091,
            });

        Assert.Equal(202, response.StatusCode);
        Assert.Contains("\"Accepted\": true", response.Body);
        Assert.Contains("\"CurrentBindAddress\": \"0.0.0.0\"", response.Body);
        Assert.Contains("\"RolledBack\": false", response.Body);
    }

    [Xunit.Fact]
    public void ManagementApi_Should_Return_Conflict_When_Http_Runtime_Binding_Update_Is_Rejected()
    {
        var response = Mihira.Host.HostManagementApiHandler.Handle(
            CreateContext(
                httpRuntimeBindingMutationAction: (_, _) => new Mihira.Host.HostManagementHttpRuntimeBindingMutationResult
                {
                    Accepted = false,
                    Message = "Control-plane HTTP binding requires a valid port in range 1-65535.",
                    PreviousBindAddress = "127.0.0.1",
                    PreviousPort = 9090,
                    CurrentBindAddress = "127.0.0.1",
                    CurrentPort = 9090,
                    RuntimePhase = "Running",
                    RolledBack = false,
                }),
            new Mihira.Host.HostManagementRequest
            {
                Operation = Mihira.Host.HostManagementOperation.HttpRuntimeBindingUpdate,
                BindAddress = "127.0.0.1",
                Port = 70000,
            });

        Assert.Equal(409, response.StatusCode);
        Assert.Contains("valid port", response.Body);
    }

    [Xunit.Fact]
    public void ManagementContextBuilder_Should_Create_Module_Snapshots()
    {
        var context = Mihira.Host.HostManagementContextBuilder.Build(
            CreateSnapshot(),
            [new TestModule("alpha", "1.0.0"), new TestModule("beta", "2.0.0")],
            () => new Mihira.Host.HostManagementReloadResult
            {
                Accepted = true,
                Message = "Reload triggered.",
            },
            new Mihira.Host.HostControlPlaneBindingOptions
            {
                Enabled = true,
                ListenerKind = Mihira.Host.HostControlPlaneListenerKind.HttpRuntime,
                BindAddress = "127.0.0.1",
                Port = 9090,
                Source = "test",
            });

        Assert.Equal(2, context.Modules.Count);
        Assert.Equal("alpha", context.Modules[0].Name);
        Assert.Equal(Mihira.Host.HostManagedModulePhase.Registered, context.Modules[0].Phase);
        Assert.NotNull(context.ReloadAction);
        Assert.NotNull(context.ControlPlaneBinding);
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
                UpdatedAt = DateTimeOffset.Parse("2026-05-02T10:00:00+08:00"),
                Reason = "host-running",
                Summary = summary,
            },
            new Mihira.Host.HostRuntimeActivation
            {
                Generation = 1,
                ActivatedAt = DateTimeOffset.Parse("2026-05-02T09:59:00+08:00"),
                LoadedAt = DateTimeOffset.Parse("2026-05-02T09:58:00+08:00"),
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
                    LoadedAt = DateTimeOffset.Parse("2026-05-02T09:58:00+08:00"),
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
                RestartCount = 1,
                LastRestartAttemptedAt = DateTimeOffset.Parse("2026-05-02T10:10:00+08:00"),
                LastRestartCompletedAt = DateTimeOffset.Parse("2026-05-02T10:10:01+08:00"),
                LastRestartSucceeded = true,
                LastRestartMessage = "HTTP runtime restarted.",
                LastBindingMutationAttemptedAt = DateTimeOffset.Parse("2026-05-02T10:20:00+08:00"),
                LastBindingMutationCompletedAt = DateTimeOffset.Parse("2026-05-02T10:20:01+08:00"),
                LastBindingMutationSucceeded = true,
                LastBindingMutationRolledBack = false,
                LastBindingMutationMessage = "HTTP runtime binding updated and restart triggered.",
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
