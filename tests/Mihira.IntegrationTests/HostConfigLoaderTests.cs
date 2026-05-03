using Mihira.Host;

namespace Mihira.IntegrationTests;

public sealed class HostConfigLoaderTests
{
    [Xunit.Fact]
    public void HostConfigLoader_Should_Load_Yaml_Config_From_Path()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mihira-test-{Guid.NewGuid():n}.yaml");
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

            var loaded = HostConfigLoader.LoadFromPath(path);

            Assert.Equal(Path.GetFullPath(path), loaded.Path);
            Assert.Equal("yaml", loaded.Snapshot.Format);
            Assert.Equal("rule", loaded.Config.General.Mode);
            Assert.Contains("DIRECT", loaded.Config.Proxies.Definitions.Keys, StringComparer.OrdinalIgnoreCase);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Xunit.Fact]
    public void Program_Should_Parse_Config_Path_From_Long_And_Short_Options()
    {
        Assert.Equal("a.yaml", InvokeParseConfigPath(["--config", "a.yaml"]));
        Assert.Equal("b.yaml", InvokeParseConfigPath(["-c", "b.yaml"]));
        Assert.Null(InvokeParseConfigPath(["--other", "x"]));
    }

    [Xunit.Fact]
    public void HostConfigLoader_Should_Feed_Runtime_Bootstrap()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mihira-test-{Guid.NewGuid():n}.yaml");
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

            var loaded = HostConfigLoader.LoadFromPath(path);
            var composition = Mihira.Host.HostRuntimeBootstrap.CreateFromConfig(loaded.Config, new TestLogger());

            Assert.NotNull(composition.Config);
            Assert.NotNull(composition.NetworkCatalog);
            Assert.Contains("DIRECT", composition.ProtocolCatalog.Outbounds.Keys, StringComparer.OrdinalIgnoreCase);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static string? InvokeParseConfigPath(string[] args)
    {
        var method = typeof(Mihira.Host.Program).GetMethod("ParseConfigPath", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        return (string?)method!.Invoke(null, [args]);
    }

    private sealed class TestLogger : Mihira.Core.Logging.IMihiraLogger
    {
        public void Trace(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Debug(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Information(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Warning(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Error(string message, Exception? exception = null, IReadOnlyDictionary<string, object?>? fields = null) { }
    }
}
