using Mihira.Core.Logging;
using Mihira.Core.Modularity;

namespace Mihira.IntegrationTests;

public sealed class HostHttpControlPlaneListenerTests
{
    [Xunit.Fact]
    public async Task HttpControlPlaneListener_Should_Return_503_When_Not_Running()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-loopback");

        var response = await listener.ProcessAsync(new Mihira.Host.HostHttpControlPlaneRequest
        {
            Method = "GET",
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        Assert.Equal(503, response.StatusCode);
        Assert.Equal("HTTP control plane listener is not running", response.Body);
    }

    [Xunit.Fact]
    public async Task HttpControlPlaneListener_Should_Dispatch_Get_Diagnostics_And_Post_Reload()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-loopback");
        var server = CreateServer(listener);

        await server.InitializeAsync(CancellationToken.None);
        await server.StartAsync(CancellationToken.None);

        var diagnostics = await listener.ProcessAsync(new Mihira.Host.HostHttpControlPlaneRequest
        {
            Method = "GET",
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        var reload = await listener.ProcessAsync(new Mihira.Host.HostHttpControlPlaneRequest
        {
            Method = "POST",
            Path = "/api/reload",
            Accept = "application/json",
        });

        Assert.Equal(200, diagnostics.StatusCode);
        Assert.Equal("text/plain; charset=utf-8", diagnostics.ContentType);
        Assert.Contains("phase=Running", diagnostics.Body);

        Assert.Equal(202, reload.StatusCode);
        Assert.Equal("application/json; charset=utf-8", reload.ContentType);
        Assert.Contains("\"Accepted\": true", reload.Body);
    }

    [Xunit.Fact]
    public async Task HttpControlPlaneListener_Should_Reject_Invalid_Method()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-loopback");
        var server = CreateServer(listener);

        await server.InitializeAsync(CancellationToken.None);
        await server.StartAsync(CancellationToken.None);

        var response = await listener.ProcessAsync(new Mihira.Host.HostHttpControlPlaneRequest
        {
            Method = "GET",
            Path = "/api/reload",
            Accept = "application/json",
        });

        Assert.Equal(405, response.StatusCode);
        Assert.Equal("Method Not Allowed", response.Body);
    }

    [Xunit.Fact]
    public async Task HttpControlPlaneListener_Should_Require_Post_For_Http_Runtime_Mutations()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-loopback");
        var server = CreateServer(listener);

        await server.InitializeAsync(CancellationToken.None);
        await server.StartAsync(CancellationToken.None);

        var restart = await listener.ProcessAsync(new Mihira.Host.HostHttpControlPlaneRequest
        {
            Method = "GET",
            Path = "/api/http-runtime/restart",
            Accept = "application/json",
        });

        var bindingUpdate = await listener.ProcessAsync(new Mihira.Host.HostHttpControlPlaneRequest
        {
            Method = "GET",
            Path = "/api/http-runtime/binding/update?bind=0.0.0.0&port=9091",
            Accept = "application/json",
        });

        Assert.Equal(405, restart.StatusCode);
        Assert.Equal("Method Not Allowed", restart.Body);
        Assert.Equal(405, bindingUpdate.StatusCode);
        Assert.Equal("Method Not Allowed", bindingUpdate.Body);
    }

    private static Mihira.Host.HostEmbeddedControlPlaneServer CreateServer(Mihira.Host.HostHttpControlPlaneListener listener)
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
                UpdatedAt = DateTimeOffset.Parse("2026-05-02T15:00:00+08:00"),
                Reason = "host-running",
                Summary = summary,
            },
            new Mihira.Host.HostRuntimeActivation
            {
                Generation = 1,
                ActivatedAt = DateTimeOffset.Parse("2026-05-02T14:59:00+08:00"),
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
