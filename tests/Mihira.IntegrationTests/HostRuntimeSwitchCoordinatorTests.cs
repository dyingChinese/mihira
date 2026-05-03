using Mihira.Core.Logging;

namespace Mihira.IntegrationTests;

public sealed class HostRuntimeSwitchCoordinatorTests
{
    [Xunit.Fact]
    public void SwitchCoordinator_Should_Prepare_And_Commit_New_Activation()
    {
        var logger = new TestLogger();
        var initial = Mihira.Host.HostRuntimeBootstrap.CreateDefault(logger);
        var coordinator = new Mihira.Host.HostRuntimeSwitchCoordinator(initial, logger);

        var nextComposition = Mihira.Host.HostRuntimeBootstrap.CreateDefault(logger);
        var prepared = coordinator.PrepareNext(nextComposition);
        var result = coordinator.Commit(prepared);

        Assert.Equal(0, result.Previous.Generation);
        Assert.Equal(1, result.Current.Generation);
        Assert.Same(result.Current, coordinator.Current);
        Assert.Same(nextComposition, coordinator.Current.Composition);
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

