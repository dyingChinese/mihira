using Mihira.Core.Logging;

namespace Mihira.IntegrationTests;

public sealed class HostRuntimeStateCoordinatorTests
{
    [Xunit.Fact]
    public void StateCoordinator_Should_Track_Phase_Transitions()
    {
        var logger = new TestLogger();
        var runtime = Mihira.Host.HostRuntimeBootstrap.CreateDefault(logger);
        var coordinator = new Mihira.Host.HostRuntimeStateCoordinator(runtime, logger);

        Assert.Equal(Mihira.Host.HostRuntimePhase.Created, coordinator.Current.Phase);

        var starting = coordinator.TransitionTo(Mihira.Host.HostRuntimePhase.Starting, runtime, "module-start");
        var running = coordinator.TransitionTo(Mihira.Host.HostRuntimePhase.Running, runtime, "host-running");

        Assert.Equal(Mihira.Host.HostRuntimePhase.Starting, starting.Phase);
        Assert.Equal("module-start", starting.Reason);
        Assert.Equal(Mihira.Host.HostRuntimePhase.Running, running.Phase);
        Assert.Equal("host-running", running.Reason);
        Assert.Same(running, coordinator.Current);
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

