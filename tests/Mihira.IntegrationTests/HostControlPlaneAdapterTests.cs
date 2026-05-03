using Mihira.Core.Logging;
using Mihira.Core.Modularity;

namespace Mihira.IntegrationTests;

public sealed class HostControlPlaneAdapterTests
{
    [Xunit.Fact]
    public void ControlPlaneRouteMapper_Should_Resolve_Route_Kinds()
    {
        Assert.Equal(Mihira.Host.HostControlPlaneRouteKind.Diagnostics, Mihira.Host.HostControlPlaneRouteMapper.Resolve("/diagnostics"));
        Assert.Equal(Mihira.Host.HostControlPlaneRouteKind.Diagnostics, Mihira.Host.HostControlPlaneRouteMapper.Resolve("/diagnostics?verbose=true"));
        Assert.Equal(Mihira.Host.HostControlPlaneRouteKind.Diagnostics, Mihira.Host.HostControlPlaneRouteMapper.Resolve("/health"));
        Assert.Equal(Mihira.Host.HostControlPlaneRouteKind.Management, Mihira.Host.HostControlPlaneRouteMapper.Resolve("/api/runtime"));
        Assert.Equal(Mihira.Host.HostControlPlaneRouteKind.Management, Mihira.Host.HostControlPlaneRouteMapper.Resolve("/api/reload"));
        Assert.Equal(Mihira.Host.HostControlPlaneRouteKind.Management, Mihira.Host.HostControlPlaneRouteMapper.Resolve("/api/http-runtime/binding/update?bind=0.0.0.0&port=9091"));
        Assert.Equal(Mihira.Host.HostControlPlaneRouteKind.Unknown, Mihira.Host.HostControlPlaneRouteMapper.Resolve("/unknown"));
    }

    [Xunit.Fact]
    public void ControlPlaneTransportAdapter_Should_Dispatch_Diagnostics_And_Management()
    {
        var context = Mihira.Host.HostControlPlaneContextBuilder.Build(
            CreateSnapshot(),
            [new TestModule("alpha", "1.0.0")],
            () => new Mihira.Host.HostManagementReloadResult
            {
                Accepted = true,
                Message = "Reload triggered.",
                PreviousGeneration = 1,
                CurrentGeneration = 2,
            });

        var diagnostics = Mihira.Host.HostControlPlaneTransportAdapter.Handle(
            context,
            new Mihira.Host.HostControlPlaneTransportRequest
            {
                Path = "/diagnostics",
                Accept = "text/plain",
            });

        var management = Mihira.Host.HostControlPlaneTransportAdapter.Handle(
            context,
            new Mihira.Host.HostControlPlaneTransportRequest
            {
                Path = "/api/modules",
            });

        var reload = Mihira.Host.HostControlPlaneTransportAdapter.Handle(
            context,
            new Mihira.Host.HostControlPlaneTransportRequest
            {
                Path = "/api/reload",
            });

        Assert.Equal(200, diagnostics.StatusCode);
        Assert.Equal("text/plain; charset=utf-8", diagnostics.ContentType);
        Assert.Contains("phase=Running", diagnostics.Body);

        Assert.Equal(200, management.StatusCode);
        Assert.Equal("application/json; charset=utf-8", management.ContentType);
        Assert.Contains("\"Name\": \"alpha\"", management.Body);

        Assert.Equal(202, reload.StatusCode);
        Assert.Contains("\"Accepted\": true", reload.Body);

        var diagnosticsWithQuery = Mihira.Host.HostControlPlaneTransportAdapter.Handle(
            context,
            new Mihira.Host.HostControlPlaneTransportRequest
            {
                Path = "/diagnostics?verbose=true",
                Accept = "text/plain",
            });

        Assert.Equal(200, diagnosticsWithQuery.StatusCode);
        Assert.Contains("phase=Running", diagnosticsWithQuery.Body);
    }

    [Xunit.Fact]
    public void ControlPlaneTransportAdapter_Should_Return_Not_Found_For_Unknown_Path()
    {
        var response = Mihira.Host.HostControlPlaneTransportAdapter.Handle(
            Mihira.Host.HostControlPlaneContextBuilder.Build(CreateSnapshot(), []),
            new Mihira.Host.HostControlPlaneTransportRequest
            {
                Path = "/api/unknown",
            });

        Assert.Equal(404, response.StatusCode);
        Assert.Equal("text/plain; charset=utf-8", response.ContentType);
        Assert.Equal("Not Found", response.Body);
    }

    private static Mihira.Host.HostRuntimeDiagnosticsSnapshot CreateSnapshot()
    {
        var logger = new TestLogger();
        var runtime = Mihira.Host.HostRuntimeBootstrap.CreateDefault(logger);
        var summary = new Mihira.Host.HostRuntimeSummary
        {
            IsConfigDriven = false,
            RuleTopLevelCount = 1,
            RuleSubRuleSetCount = 0,
            ProtocolOutboundCount = 1,
            ProtocolGroupCount = 0,
            ListenerCount = 0,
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
                UpdatedAt = DateTimeOffset.Parse("2026-05-02T12:00:00+08:00"),
                Reason = "host-running",
                Summary = summary,
            },
            new Mihira.Host.HostRuntimeActivation
            {
                Generation = 1,
                ActivatedAt = DateTimeOffset.Parse("2026-05-02T11:59:00+08:00"),
                LoadedAt = null,
                Composition = runtime,
                Summary = summary,
            });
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
}
