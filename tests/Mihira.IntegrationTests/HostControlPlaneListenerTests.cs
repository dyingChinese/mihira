using Mihira.Core.Logging;
using Mihira.Core.Modularity;

namespace Mihira.IntegrationTests;

public sealed class HostControlPlaneListenerTests
{
    [Xunit.Fact]
    public async Task InMemoryListener_Should_Return_503_When_Not_Bound()
    {
        var listener = new Mihira.Host.InMemoryHostControlPlaneListener("loopback");

        var response = await listener.SendAsync(new Mihira.Host.HostControlPlaneTransportRequest
        {
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        Assert.Equal(503, response.StatusCode);
        Assert.Equal("Control plane listener is not running", response.Body);
    }

    [Xunit.Fact]
    public async Task EmbeddedServer_Should_Bind_And_Unbind_InMemory_Listener()
    {
        var listener = new Mihira.Host.InMemoryHostControlPlaneListener("loopback");
        var server = CreateServer(listener);

        await server.InitializeAsync(CancellationToken.None);
        await server.StartAsync(CancellationToken.None);

        var running = await listener.SendAsync(new Mihira.Host.HostControlPlaneTransportRequest
        {
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        await server.StopAsync(CancellationToken.None);

        var stopped = await listener.SendAsync(new Mihira.Host.HostControlPlaneTransportRequest
        {
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        Assert.Equal(200, running.StatusCode);
        Assert.Contains("phase=Running", running.Body);
        Assert.Equal(503, stopped.StatusCode);
        Assert.Equal("Control plane listener is not running", stopped.Body);
    }

    private static Mihira.Host.HostEmbeddedControlPlaneServer CreateServer(Mihira.Host.InMemoryHostControlPlaneListener listener)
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
                UpdatedAt = DateTimeOffset.Parse("2026-05-02T14:00:00+08:00"),
                Reason = "host-running",
                Summary = summary,
            },
            new Mihira.Host.HostRuntimeActivation
            {
                Generation = 1,
                ActivatedAt = DateTimeOffset.Parse("2026-05-02T13:59:00+08:00"),
                LoadedAt = null,
                Composition = runtime,
                Summary = summary,
            });

        var modules = new List<IModule> { new TestModule("alpha", "1.0.0") };
        var provider = new Mihira.Host.HostControlPlaneContextProvider(
            () => snapshot,
            () => modules,
            () => new Mihira.Host.HostManagementReloadResult
            {
                Accepted = true,
                Message = "Reload triggered.",
                PreviousGeneration = 1,
                CurrentGeneration = 2,
            });

        return new Mihira.Host.HostEmbeddedControlPlaneServer(provider, [listener], logger);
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

