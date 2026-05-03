using Mihira.Core.Logging;
using Mihira.Core.Modularity;

namespace Mihira.IntegrationTests;

public sealed class HostHttpNetworkControlPlaneModuleTests
{
    [Xunit.Fact]
    public void HttpListenerAcceptor_Should_Build_Prefix_For_Runtime_Binding()
    {
        var prefix = Mihira.Host.HostHttpListenerHostHttpExchangeAcceptor.BuildPrefix(
            new Mihira.Host.HostControlPlaneBindingOptions
            {
                Enabled = true,
                ListenerKind = Mihira.Host.HostControlPlaneListenerKind.HttpRuntime,
                BindAddress = "0.0.0.0",
                Port = 9090,
                Source = "test",
            });

        Assert.Equal("http://+:9090/", prefix);
    }

    [Xunit.Fact]
    public async Task HttpNetworkControlPlaneModule_Should_Accept_Bridge_And_Flush()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-runtime");
        var server = CreateServer(listener);
        await server.InitializeAsync(CancellationToken.None);
        await server.StartAsync(CancellationToken.None);

        var accepted = new FakeAcceptedExchange(new Mihira.Host.HostRawHttpExchange
        {
            Request = new Mihira.Host.HostRawHttpRequest
            {
                Method = "GET",
                Path = "/diagnostics",
                Accept = "text/plain",
            },
        });
        var acceptor = new FakeAcceptor([accepted]);
        var module = new Mihira.Host.HostHttpNetworkControlPlaneModule(listener, acceptor, new TestLogger());

        await module.InitializeAsync(CancellationToken.None);
        await module.StartAsync(CancellationToken.None);

        await WaitUntilAsync(() => accepted.Flushed, TimeSpan.FromSeconds(2));

        Assert.NotNull(accepted.Exchange.Response);
        Assert.Equal(200, accepted.Exchange.Response!.StatusCode);
        Assert.Contains("phase=Running", accepted.Exchange.Response.Body);
        Assert.True(accepted.Flushed);
        Assert.Equal(Mihira.Host.HostHttpRuntimePhase.Running, module.CurrentStatus.Phase);

        await module.StopAsync(CancellationToken.None);
        await module.DisposeAsync();
    }

    [Xunit.Fact]
    public async Task HttpNetworkControlPlaneModuleFactory_Should_Create_Module_For_Runtime_Binding()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-runtime");
        var module = Mihira.Host.HostHttpNetworkControlPlaneModuleFactory.Create(
            new Mihira.Host.HostControlPlaneBindingCoordinator(
                new Mihira.Host.HostControlPlaneBindingOptions
                {
                    Enabled = true,
                    ListenerKind = Mihira.Host.HostControlPlaneListenerKind.HttpRuntime,
                    BindAddress = "127.0.0.1",
                    Port = 9090,
                    Source = "test",
                }),
            [listener],
            new TestLogger(),
            _ => new FakeAcceptor([]));

        Assert.NotNull(module);
        Assert.Equal("http-control-plane-runtime", module!.Name);
    }

    [Xunit.Fact]
    public async Task HttpNetworkControlPlaneModule_Should_Enter_Faulted_When_Acceptor_Start_Fails()
    {
        var module = new Mihira.Host.HostHttpNetworkControlPlaneModule(
            new Mihira.Host.HostHttpControlPlaneListener("http-runtime"),
            new FailingStartAcceptor(),
            new TestLogger());

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await module.StartAsync(CancellationToken.None));

        Assert.Equal(Mihira.Host.HostHttpRuntimePhase.Faulted, module.CurrentStatus.Phase);
        Assert.Contains("start failed", module.CurrentStatus.LastError!, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public async Task HttpNetworkControlPlaneModule_Should_Record_Accept_Failure_And_Stop_Cleanly()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-runtime");
        var server = CreateServer(listener);
        await server.InitializeAsync(CancellationToken.None);
        await server.StartAsync(CancellationToken.None);

        var module = new Mihira.Host.HostHttpNetworkControlPlaneModule(
            listener,
            new ThrowingAcceptAcceptor(),
            new TestLogger());

        await module.StartAsync(CancellationToken.None);
        await WaitUntilAsync(() => module.CurrentStatus.LastError is not null, TimeSpan.FromSeconds(2));

        Assert.Equal(Mihira.Host.HostHttpRuntimePhase.Faulted, module.CurrentStatus.Phase);
        Assert.Contains("accept-failed", module.CurrentStatus.LastError!);

        await module.StopAsync(CancellationToken.None);
        Assert.Equal(Mihira.Host.HostHttpRuntimePhase.Stopped, module.CurrentStatus.Phase);
        Assert.False(module.CurrentStatus.IsDraining);
        await module.DisposeAsync();
    }

    [Xunit.Fact]
    public async Task HttpNetworkControlPlaneModule_Should_Restart_With_Recreated_Acceptor()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-runtime");
        var firstAcceptor = new RestartTrackingAcceptor("acceptor-1");
        var secondAcceptor = new RestartTrackingAcceptor("acceptor-2");
        var queue = new Queue<RestartTrackingAcceptor>(new[] { secondAcceptor });
        var module = new Mihira.Host.HostHttpNetworkControlPlaneModule(
            listener,
            firstAcceptor,
            () => queue.Dequeue(),
            new TestLogger());

        await module.StartAsync(CancellationToken.None);
        var restart = await module.RestartAsync(CancellationToken.None);

        Assert.True(restart.Accepted);
        Assert.Equal("Running", restart.PreviousPhase);
        Assert.Equal("Running", restart.CurrentPhase);
        Assert.True(firstAcceptor.StopCalled);
        Assert.True(firstAcceptor.DisposeCalled);
        Assert.True(secondAcceptor.StartCalled);
        Assert.Equal("acceptor-2", module.CurrentStatus.AcceptorName);
        Assert.Equal(1, module.CurrentStatus.RestartCount);
        Assert.True(module.CurrentStatus.LastRestartSucceeded);
        Assert.Equal("HTTP runtime restarted.", module.CurrentStatus.LastRestartMessage);
        Assert.NotNull(module.CurrentStatus.LastRestartAttemptedAt);
        Assert.NotNull(module.CurrentStatus.LastRestartCompletedAt);

        await module.StopAsync(CancellationToken.None);
        await module.DisposeAsync();
    }

    [Xunit.Fact]
    public async Task HttpNetworkControlPlaneModule_Should_Update_Binding_And_Restart()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-runtime");
        var coordinator = new Mihira.Host.HostControlPlaneBindingCoordinator(
            new Mihira.Host.HostControlPlaneBindingOptions
            {
                Enabled = true,
                ListenerKind = Mihira.Host.HostControlPlaneListenerKind.HttpRuntime,
                BindAddress = "127.0.0.1",
                Port = 9090,
                Source = "test",
            });
        var firstAcceptor = new RestartTrackingAcceptor("acceptor-1");
        var secondAcceptor = new RestartTrackingAcceptor("acceptor-2");
        var queue = new Queue<RestartTrackingAcceptor>(new[] { secondAcceptor });
        var module = new Mihira.Host.HostHttpNetworkControlPlaneModule(
            listener,
            firstAcceptor,
            () => queue.Dequeue(),
            coordinator,
            new TestLogger());

        await module.StartAsync(CancellationToken.None);
        var result = await module.UpdateBindingAsync("0.0.0.0", 9091, CancellationToken.None);

        Assert.True(result.Accepted);
        Assert.Equal("127.0.0.1", result.PreviousBindAddress);
        Assert.Equal(9090, result.PreviousPort);
        Assert.Equal("0.0.0.0", result.CurrentBindAddress);
        Assert.Equal(9091, result.CurrentPort);
        Assert.False(result.RolledBack);
        Assert.Equal("0.0.0.0", coordinator.Current.BindAddress);
        Assert.Equal(9091, coordinator.Current.Port);
        Assert.True(firstAcceptor.DisposeCalled);
        Assert.True(secondAcceptor.StartCalled);

        await module.StopAsync(CancellationToken.None);
        await module.DisposeAsync();
    }

    [Xunit.Fact]
    public async Task HttpNetworkControlPlaneModule_Should_Roll_Back_Binding_When_Restart_Fails()
    {
        var listener = new Mihira.Host.HostHttpControlPlaneListener("http-runtime");
        var coordinator = new Mihira.Host.HostControlPlaneBindingCoordinator(
            new Mihira.Host.HostControlPlaneBindingOptions
            {
                Enabled = true,
                ListenerKind = Mihira.Host.HostControlPlaneListenerKind.HttpRuntime,
                BindAddress = "127.0.0.1",
                Port = 9090,
                Source = "test",
            });
        var firstAcceptor = new RestartTrackingAcceptor("acceptor-1");
        var module = new Mihira.Host.HostHttpNetworkControlPlaneModule(
            listener,
            firstAcceptor,
            () => new FailingStartAcceptor(),
            coordinator,
            new TestLogger());

        await module.StartAsync(CancellationToken.None);
        var result = await module.UpdateBindingAsync("0.0.0.0", 9091, CancellationToken.None);

        Assert.False(result.Accepted);
        Assert.True(result.RolledBack);
        Assert.Equal("127.0.0.1", coordinator.Current.BindAddress);
        Assert.Equal(9090, coordinator.Current.Port);
        Assert.False(module.CurrentStatus.LastBindingMutationSucceeded);
        Assert.True(module.CurrentStatus.LastBindingMutationRolledBack);
        Assert.Contains("binding update failed", module.CurrentStatus.LastBindingMutationMessage);

        await module.DisposeAsync();
    }

    private static async Task WaitUntilAsync(Func<bool> predicate, TimeSpan timeout)
    {
        var started = DateTime.UtcNow;
        while (!predicate())
        {
            if (DateTime.UtcNow - started > timeout)
            {
                throw new TimeoutException("Condition was not met in time.");
            }

            await Task.Delay(20);
        }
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
                UpdatedAt = DateTimeOffset.Parse("2026-05-03T09:00:00+08:00"),
                Reason = "host-running",
                Summary = summary,
            },
            new Mihira.Host.HostRuntimeActivation
            {
                Generation = 1,
                ActivatedAt = DateTimeOffset.Parse("2026-05-03T08:59:00+08:00"),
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

    private sealed class FakeAcceptor(IReadOnlyList<FakeAcceptedExchange> exchanges) : Mihira.Host.IHostHttpExchangeAcceptor
    {
        private readonly Queue<FakeAcceptedExchange> _queue = new(exchanges);
        private bool _started;

        public string Name => "fake-acceptor";

        public ValueTask StartAsync(CancellationToken cancellationToken)
        {
            _started = true;
            return ValueTask.CompletedTask;
        }

        public ValueTask StopAsync(CancellationToken cancellationToken)
        {
            _started = false;
            return ValueTask.CompletedTask;
        }

        public ValueTask<Mihira.Host.IHostHttpAcceptedExchange?> AcceptAsync(CancellationToken cancellationToken)
        {
            if (!_started)
            {
                return ValueTask.FromResult<Mihira.Host.IHostHttpAcceptedExchange?>(null);
            }

            if (_queue.Count == 0)
            {
                return ValueTask.FromResult<Mihira.Host.IHostHttpAcceptedExchange?>(null);
            }

            return ValueTask.FromResult<Mihira.Host.IHostHttpAcceptedExchange?>(_queue.Dequeue());
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FailingStartAcceptor : Mihira.Host.IHostHttpExchangeAcceptor
    {
        public string Name => "failing-start-acceptor";
        public ValueTask StartAsync(CancellationToken cancellationToken) => ValueTask.FromException(new InvalidOperationException("start failed"));
        public ValueTask StopAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;
        public ValueTask<Mihira.Host.IHostHttpAcceptedExchange?> AcceptAsync(CancellationToken cancellationToken) => ValueTask.FromResult<Mihira.Host.IHostHttpAcceptedExchange?>(null);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class RestartTrackingAcceptor(string name) : Mihira.Host.IHostHttpExchangeAcceptor
    {
        public string Name => name;
        public bool StartCalled { get; private set; }
        public bool StopCalled { get; private set; }
        public bool DisposeCalled { get; private set; }

        public ValueTask StartAsync(CancellationToken cancellationToken)
        {
            StartCalled = true;
            return ValueTask.CompletedTask;
        }

        public ValueTask StopAsync(CancellationToken cancellationToken)
        {
            StopCalled = true;
            return ValueTask.CompletedTask;
        }

        public ValueTask<Mihira.Host.IHostHttpAcceptedExchange?> AcceptAsync(CancellationToken cancellationToken)
            => ValueTask.FromResult<Mihira.Host.IHostHttpAcceptedExchange?>(null);

        public ValueTask DisposeAsync()
        {
            DisposeCalled = true;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class ThrowingAcceptAcceptor : Mihira.Host.IHostHttpExchangeAcceptor
    {
        private bool _started;
        public string Name => "throwing-accept-acceptor";
        public ValueTask StartAsync(CancellationToken cancellationToken)
        {
            _started = true;
            return ValueTask.CompletedTask;
        }

        public ValueTask StopAsync(CancellationToken cancellationToken)
        {
            _started = false;
            return ValueTask.CompletedTask;
        }

        public ValueTask<Mihira.Host.IHostHttpAcceptedExchange?> AcceptAsync(CancellationToken cancellationToken)
        {
            if (!_started)
            {
                return ValueTask.FromResult<Mihira.Host.IHostHttpAcceptedExchange?>(null);
            }

            return ValueTask.FromException<Mihira.Host.IHostHttpAcceptedExchange?>(new InvalidOperationException("accept boom"));
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeAcceptedExchange(Mihira.Host.HostRawHttpExchange exchange) : Mihira.Host.IHostHttpAcceptedExchange
    {
        public Mihira.Host.HostRawHttpExchange Exchange { get; } = exchange;
        public bool Flushed { get; private set; }

        public ValueTask FlushAsync(CancellationToken cancellationToken)
        {
            Flushed = true;
            return ValueTask.CompletedTask;
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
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
