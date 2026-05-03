using Mihira.Core.Config;
using Xunit;

namespace Mihira.Tests;

public sealed class YamlReadWriteTests
{
    [Fact]
    public void 可以读写常用配置项()
    {
        var yaml =
            "mixed-port: 7890\n" +
            "mode: rule\n" +
            "log-level: info\n" +
            "dns:\n" +
            "  enable: false\n";

        var doc = MihomoConfigDocument.FromYaml(yaml);
        doc.设置代理端口(18080);
        doc.设置运行模式("global");
        doc.设置日志级别("debug");
        doc.设置DNS启用(true);

        var (ok, msg) = MihomoConfigValidator.校验(doc);
        Assert.True(ok, msg);

        var outYaml = doc.ToYaml();
        var doc2 = MihomoConfigDocument.FromYaml(outYaml);

        Assert.Equal(18080, doc2.获取代理端口());
        Assert.Equal("global", doc2.获取运行模式());
        Assert.Equal("debug", doc2.获取日志级别());
        Assert.True(doc2.获取DNS启用());
    }
}

