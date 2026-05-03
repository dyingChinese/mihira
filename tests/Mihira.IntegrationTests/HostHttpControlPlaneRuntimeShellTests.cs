using Mihira.Core.Logging;
using Mihira.Core.Modularity;

namespace Mihira.IntegrationTests;

public sealed class HostHttpControlPlaneRuntimeShellTests
{
    [Xunit.Fact]
    public async Task HttpControlPlaneRuntimeShell_Should_Accept_Through_Outer_Shell()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-loopback");
        var shell = new Mihira.Host.HostHttpControlPlaneRuntimeShell(listener);
        var server = CreateServer(listener);

        await server.InitializeAsync(CancellationToken.None);
        await server.StartAsync(CancellationToken.None);
        await shell.StartAsync(CancellationToken.None);

        var diagnostics = await shell.AcceptAsync(new Mihira.Host.HostRawHttpRequest
        {
            Method = "GET",
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        var reload = await shell.AcceptAsync(new Mihira.Host.HostRawHttpRequest
        {
            Method = "POST",
            Path = "/api/reload",
            Accept = "application/json",
        });

        Assert.Equal(200, diagnostics.StatusCode);
        Assert.Contains("phase=Running", diagnostics.Body);

        Assert.Equal(202, reload.StatusCode);
        Assert.Contains("\"Accepted\": true", reload.Body);
    }

    [Xunit.Fact]
    public async Task HttpControlPlaneRuntimeShell_Should_Return_503_After_Stop()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-loopback");
        var shell = new Mihira.Host.HostHttpControlPlaneRuntimeShell(listener);
        var server = CreateServer(listener);

        await server.InitializeAsync(CancellationToken.None);
        await server.StartAsync(CancellationToken.None);
        await shell.StartAsync(CancellationToken.None);
        await shell.StopAsync(CancellationToken.None);

        var response = await shell.AcceptAsync(new Mihira.Host.HostRawHttpRequest
        {
            Method = "GET",
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        Assert.Equal(503, response.StatusCode);
        Assert.Equal("HTTP socket acceptor is not running", response.Body);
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
                UpdatedAt = DateTimeOffset.Parse("2026-05-02T18:00:00+08:00"),
                Reason = "host-running",
                Summary = summary,
            },
            new Mihira.Host.HostRuntimeActivation
            {
                Generation = 1,
                ActivatedAt = DateTimeOffset.Parse("2026-05-02T17:59:00+08:00"),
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

