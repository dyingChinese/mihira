using Mihira.Core.Logging;
using Mihira.Core.Modularity;

namespace Mihira.IntegrationTests;

public sealed class HostEmbeddedControlPlaneServerTests
{
    [Xunit.Fact]
    public async Task EmbeddedControlPlaneServer_Should_Return_503_When_Not_Started()
    {
        var server = CreateServer(out _);

        var response = await server.HandleAsync(new Mihira.Host.HostControlPlaneTransportRequest
        {
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        Assert.Equal(503, response.StatusCode);
        Assert.Equal("Control plane is not running", response.Body);
    }

    [Xunit.Fact]
    public async Task EmbeddedControlPlaneServer_Should_Dispatch_After_Start()
    {
        var server = CreateServer(out _);
        await server.InitializeAsync(CancellationToken.None);
        await server.StartAsync(CancellationToken.None);

        var diagnostics = await server.HandleAsync(new Mihira.Host.HostControlPlaneTransportRequest
        {
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        var runtime = await server.HandleAsync(new Mihira.Host.HostControlPlaneTransportRequest
        {
            Path = "/api/runtime",
        });

        Assert.Equal(200, diagnostics.StatusCode);
        Assert.Contains("phase=Running", diagnostics.Body);

        Assert.Equal(200, runtime.StatusCode);
        Assert.Contains("\"Overview\"", runtime.Body);
    }

    [Xunit.Fact]
    public async Task EmbeddedControlPlaneServer_Should_Expose_Reload_Action_Through_Control_Plane()
    {
        var server = CreateServer(out var reloadTriggered);
        await server.InitializeAsync(CancellationToken.None);
        await server.StartAsync(CancellationToken.None);

        var reload = await server.HandleAsync(new Mihira.Host.HostControlPlaneTransportRequest
        {
            Path = "/api/reload",
        });

        Assert.Equal(202, reload.StatusCode);
        Assert.True(reloadTriggered());
        Assert.Contains("\"Accepted\": true", reload.Body);
    }

    private static Mihira.Host.HostEmbeddedControlPlaneServer CreateServer(out Func<bool> reloadTriggered)
    {
        var logger = new TestLogger();
        var runtime = Mihira.Host.HostRuntimeBootstrap.CreateDefault(logger);
        var summary = Mihira.Host.HostRuntimeDiagnostics.CreateSummary(runtime);
        var snapshot = Mihira.Host.HostRuntimeDiagnostics.CreateSnapshot(
            runtime,
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Running,
                Generation = 1,
                UpdatedAt = DateTimeOffset.Parse("2026-05-02T13:00:00+08:00"),
                Reason = "host-running",
                Summary = summary,
            },
            new Mihira.Host.HostRuntimeActivation
            {
                Generation = 1,
                ActivatedAt = DateTimeOffset.Parse("2026-05-02T12:59:00+08:00"),
                LoadedAt = null,
                Composition = runtime,
                Summary = summary,
            });

        var modules = new List<IModule> { new TestModule("alpha", "1.0.0") };
        var invoked = false;
        reloadTriggered = () => invoked;

        var provider = new Mihira.Host.HostControlPlaneContextProvider(
            () => snapshot,
            () => modules,
            () =>
            {
                invoked = true;
                return new Mihira.Host.HostManagementReloadResult
                {
                    Accepted = true,
                    Message = "Reload triggered.",
                    PreviousGeneration = 1,
                    CurrentGeneration = 2,
                };
            });

        return new Mihira.Host.HostEmbeddedControlPlaneServer(provider, logger);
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

