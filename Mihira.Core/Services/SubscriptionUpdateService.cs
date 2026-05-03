using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using Mihira.Core.Models;
using Mihira.Infrastructure.Abstractions;

namespace Mihira.Core.Services;

public sealed class SubscriptionUpdateService
{
    private readonly IAppPaths _paths;
    private readonly IFileSystem _fs;
    private readonly IHttpService _http;
    private readonly SubscriptionService _subs;
    private readonly LogService _log;

    public SubscriptionUpdateService(IAppPaths paths, IFileSystem fs, IHttpService http, SubscriptionService subs, LogService log)
    {
        _paths = paths;
        _fs = fs;
        _http = http;
        _subs = subs;
        _log = log;
    }

    public async Task<(bool Success, string Message)> 更新全部Async(CancellationToken cancellationToken)
    {
        try
        {
            _paths.EnsureCreated();
            var enabled = _subs.Items.Where(x => x.启用 && !string.IsNullOrWhiteSpace(x.链接)).OrderBy(x => x.排序).ToList();
            if (enabled.Count == 0)
                return (false, "没有启用的订阅。");

            foreach (var sub in enabled)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (ok, msg) = await 更新单个Async(sub, cancellationToken).ConfigureAwait(false);
                _log.Add(ok ? $"订阅更新成功：{sub.名称}" : $"订阅更新失败：{sub.名称} - {msg}");
            }

            await _subs.SaveAsync(cancellationToken).ConfigureAwait(false);
            return (true, "订阅更新完成。");
        }
        catch (OperationCanceledException)
        {
            return (false, "操作已取消。");
        }
        catch (Exception ex)
        {
            return (false, $"更新订阅失败：{ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> 更新单个Async(SubscriptionItem item, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(item.链接))
                return (false, "订阅链接为空。");

            _paths.EnsureCreated();
            var yaml = await _http.GetStringAsync(item.链接, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(yaml))
                return (false, "订阅内容为空。");

            var fileName = item.Provider文件名;
            if (string.IsNullOrWhiteSpace(fileName))
            {
                fileName = $"{item.Id}.yaml";
                item.Provider文件名 = fileName;
            }

            var path = Path.Combine(_paths.ProvidersDir, fileName);
            await _fs.WriteAllTextAsync(path, yaml, cancellationToken).ConfigureAwait(false);

            item.上次更新 = DateTimeOffset.Now;
            return (true, "订阅已写入本地文件。");
        }
        catch (OperationCanceledException)
        {
            return (false, "操作已取消。");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<(bool Success, string Message, List<string> Nodes)> 读取节点Async(SubscriptionItem item, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(item.Provider文件名))
                return (false, "该订阅尚未下载。", new List<string>());

            var path = Path.Combine(_paths.ProvidersDir, item.Provider文件名);
            if (!_fs.FileExists(path))
                return (false, "订阅文件不存在。", new List<string>());

            var yaml = await _fs.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            var deserializer = new DeserializerBuilder()
                .WithNamingConvention(NullNamingConvention.Instance)
                .IgnoreUnmatchedProperties()
                .Build();

            var obj = deserializer.Deserialize<object?>(yaml);
            if (obj is not Dictionary<object, object?> dict)
                return (false, "订阅 YAML 结构无法识别。", new List<string>());

            if (!dict.TryGetValue("proxies", out var proxiesObj) || proxiesObj is not List<object?> list)
                return (true, "订阅不包含 proxies 列表。", new List<string>());

            var names = new List<string>();
            foreach (var p in list)
            {
                if (p is Dictionary<object, object?> m && m.TryGetValue("name", out var n) && n is not null)
                    names.Add(n.ToString() ?? "");
            }

            names = names.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x).ToList();
            return (true, $"已解析节点数量：{names.Count}", names);
        }
        catch (OperationCanceledException)
        {
            return (false, "操作已取消。", new List<string>());
        }
        catch (Exception ex)
        {
            return (false, $"解析节点失败：{ex.Message}", new List<string>());
        }
    }
}

