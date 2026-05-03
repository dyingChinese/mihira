using System.Text.Json;
using Mihira.Core.Models;
using Mihira.Infrastructure.Abstractions;

namespace Mihira.Core.Services;

public sealed class SubscriptionService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly IAppPaths _paths;
    private readonly IFileSystem _fs;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public SubscriptionService(IAppPaths paths, IFileSystem fs)
    {
        _paths = paths;
        _fs = fs;
    }

    public List<SubscriptionItem> Items { get; set; } = new();

    public async Task<(bool Success, string Message)> LoadAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _paths.EnsureCreated();
            if (!_fs.FileExists(_paths.SubscriptionsFile))
            {
                Items = new List<SubscriptionItem>();
                await SaveAsync(cancellationToken).ConfigureAwait(false);
                return (true, "已创建默认订阅列表。");
            }

            var json = await _fs.ReadAllTextAsync(_paths.SubscriptionsFile, cancellationToken).ConfigureAwait(false);
            Items = JsonSerializer.Deserialize<List<SubscriptionItem>>(json, JsonOptions) ?? new List<SubscriptionItem>();
            NormalizeOrder();
            return (true, "订阅已加载。");
        }
        catch (OperationCanceledException)
        {
            return (false, "操作已取消。");
        }
        catch (Exception ex)
        {
            Items = new List<SubscriptionItem>();
            return (false, $"加载订阅失败：{ex.Message}");
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<(bool Success, string Message)> SaveAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _paths.EnsureCreated();
            NormalizeOrder();
            var json = JsonSerializer.Serialize(Items, JsonOptions);
            await _fs.WriteAllTextAsync(_paths.SubscriptionsFile, json, cancellationToken).ConfigureAwait(false);
            return (true, "订阅已保存。");
        }
        catch (OperationCanceledException)
        {
            return (false, "操作已取消。");
        }
        catch (Exception ex)
        {
            return (false, $"保存订阅失败：{ex.Message}");
        }
        finally
        {
            _gate.Release();
        }
    }

    public void NormalizeOrder()
    {
        Items = Items
            .OrderBy(x => x.排序)
            .ThenBy(x => x.名称, StringComparer.OrdinalIgnoreCase)
            .ToList();

        for (var i = 0; i < Items.Count; i++)
            Items[i].排序 = i;
    }
}
