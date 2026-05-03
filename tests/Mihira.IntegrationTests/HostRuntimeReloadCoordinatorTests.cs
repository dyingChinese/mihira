using Mihira.Core.Logging;

namespace Mihira.IntegrationTests;

public sealed class HostRuntimeReloadCoordinatorTests
{
    [Xunit.Fact]
    public void ReloadCoordinator_Should_Reload_Runtime_Composition_From_Disk()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mihira-reload-{Guid.NewGuid():n}.yaml");
        try
        {
            File.WriteAllText(path, """
mixed-port: 7890
mode: rule
proxies:
  - { name: DIRECT, type: direct }
rules:
  - MATCH,DIRECT
""");

            using var coordinator = new Mihira.Host.HostRuntimeReloadCoordinator(path, new TestLogger());
            Mihira.Host.HostRuntimeReloadedEventArgs? reloaded = null;
            coordinator.Reloaded += (_, args) => reloaded = args;

            var before = coordinator.CurrentActivation;
            var beforeLoadedAt = coordinator.CurrentLoadedConfig.Snapshot.LoadedAt;

            Thread.Sleep(20);
            File.WriteAllText(path, """
mixed-port: 7891
mode: rule
proxies:
  - { name: DIRECT, type: direct }
rules:
  - MATCH,DIRECT
""");

            coordinator.ReloadFromDisk();

            var after = coordinator.CurrentActivation;
            Assert.NotSame(before, after);
            Assert.True(coordinator.CurrentLoadedConfig.Snapshot.LoadedAt >= beforeLoadedAt);
            Assert.NotNull(reloaded);
            Assert.Equal(Path.GetFullPath(path), reloaded!.ConfigPath);
            Assert.Equal(before.Generation + 1, reloaded.CurrentActivation.Generation);
            Assert.Equal(before.Summary.ProtocolOutboundCount, reloaded.CurrentActivation.Summary.ProtocolOutboundCount);
            Assert.NotNull(reloaded.CurrentDiagnosticsSnapshot);
            Assert.Equal("Running", reloaded.CurrentDiagnosticsSnapshot!.State.Phase.ToString());
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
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
