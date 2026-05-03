using Mihira.Core.Models;
using Mihira.Core.Services;
using Mihira.Infrastructure.IO;
using Mihira.Tests.TestDoubles;
using Xunit;

namespace Mihira.Tests;

public sealed class SubscriptionPersistenceTests
{
    [Fact]
    public async Task 订阅可以保存并保持排序()
    {
        var root = Path.Combine(Path.GetTempPath(), "MihiraTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        var paths = new TestAppPaths(root);
        var fs = new LocalFileSystem();
        var svc = new SubscriptionService(paths, fs);

        svc.Items = new List<SubscriptionItem>
        {
            new() { 名称 = "B", 链接 = "http://b", 启用 = true, 排序 = 2 },
            new() { 名称 = "A", 链接 = "http://a", 启用 = true, 排序 = 1 }
        };

        var save = await svc.SaveAsync(CancellationToken.None);
        Assert.True(save.Success, save.Message);

        var svc2 = new SubscriptionService(paths, fs);
        var load = await svc2.LoadAsync(CancellationToken.None);
        Assert.True(load.Success, load.Message);

        Assert.Equal(2, svc2.Items.Count);
        Assert.Equal("A", svc2.Items[0].名称);
        Assert.Equal("B", svc2.Items[1].名称);
    }
}

