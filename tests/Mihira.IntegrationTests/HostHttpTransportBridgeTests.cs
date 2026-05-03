using Mihira.Core.Logging;
using Mihira.Core.Modularity;

namespace Mihira.IntegrationTests;

public sealed class HostHttpTransportBridgeTests
{
    [Xunit.Fact]
    public async Task HttpTransportBridge_Should_Write_Back_Response_From_Listener()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-loopback");
        var server = CreateServer(listener);

        await server.InitializeAsync(CancellationToken.None);
        await server.StartAsync(CancellationToken.None);

        var exchange = new Mihira.Host.HostRawHttpExchange
        {
            Request = new Mihira.Host.HostRawHttpRequest
            {
                Method = "GET",
                Path = "/diagnostics",
                Accept = "text/plain",
            },
        };

        var response = await Mihira.Host.HostHttpTransportBridge.ProcessAsync(
            exchange,
            listener,
            CancellationToken.None);

        Assert.Equal(200, response.StatusCode);
        Assert.Equal("text/plain; charset=utf-8", response.ContentType);
        Assert.Contains("phase=Running", response.Body);
        Assert.NotNull(exchange.Response);
        Assert.Equal(response.StatusCode, exchange.Response!.StatusCode);
        Assert.Equal(response.Body, exchange.Response.Body);
    }

    [Xunit.Fact]
    public async Task HttpTransportBridge_Should_Propagate_Method_Constraints()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-loopback");
        var server = CreateServer(listener);

        await server.InitializeAsync(CancellationToken.None);
        await server.StartAsync(CancellationToken.None);

        var exchange = new Mihira.Host.HostRawHttpExchange
        {
            Request = new Mihira.Host.HostRawHttpRequest
            {
                Method = "GET",
                Path = "/api/reload",
                Accept = "application/json",
            },
        };

        var response = await Mihira.Host.HostHttpTransportBridge.ProcessAsync(
            exchange,
            listener,
            CancellationToken.None);

        Assert.Equal(405, response.StatusCode);
        Assert.Equal("Method Not Allowed", response.Body);
        Assert.NotNull(exchange.Response);
        Assert.Equal(405, exchange.Response!.StatusCode);
    }

    [Xunit.Fact]
    public async Task HttpTransportBridge_Should_Return_503_When_Listener_Is_Not_Running()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-loopback");
        var exchange = new Mihira.Host.HostRawHttpExchange
        {
            Request = new Mihira.Host.HostRawHttpRequest
            {
                Method = "GET",
                Path = "/diagnostics",
                Accept = "text/plain",
            },
        };

        var response = await Mihira.Host.HostHttpTransportBridge.ProcessAsync(
            exchange,
            listener,
            CancellationToken.None);

        Assert.Equal(503, response.StatusCode);
        Assert.Equal("HTTP control plane listener is not running", response.Body);
        Assert.NotNull(exchange.Response);
        Assert.Equal(503, exchange.Response!.StatusCode);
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
                UpdatedAt = DateTimeOffset.Parse("2026-05-02T17:00:00+08:00"),
                Reason = "host-running",
                Summary = summary,
            },
            new Mihira.Host.HostRuntimeActivation
            {
                Generation = 1,
                ActivatedAt = DateTimeOffset.Parse("2026-05-02T16:59:00+08:00"),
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

