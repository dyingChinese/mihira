using Mihira.Core.Config;
using Xunit;

namespace Mihira.Tests;

public sealed class ConfigValidationTests
{
    [Fact]
    public void 端口超范围会失败()
    {
        var doc = MihomoConfigDocument.FromYaml("mixed-port: 0\nmode: rule\nlog-level: info\n");
        var (ok, msg) = MihomoConfigValidator.校验(doc);
        Assert.False(ok);
        Assert.Contains("端口", msg);
    }

    [Fact]
    public void 运行模式不合法会失败()
    {
        var doc = MihomoConfigDocument.FromYaml("mixed-port: 7890\nmode: abc\nlog-level: info\n");
        var (ok, msg) = MihomoConfigValidator.校验(doc);
        Assert.False(ok);
        Assert.Contains("运行模式", msg);
    }
}

