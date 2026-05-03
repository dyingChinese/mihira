using System.Text.Json;
using Mihira.Core.Models;
using Mihira.Infrastructure.Abstractions;

namespace Mihira.Core.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly IAppPaths _paths;
    private readonly IFileSystem _fs;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public SettingsService(IAppPaths paths, IFileSystem fs)
    {
        _paths = paths;
        _fs = fs;
    }

    public MihiraSettings Current { get; private set; } = new();

    public async Task<(bool Success, string Message)> LoadAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _paths.EnsureCreated();
            if (!_fs.FileExists(_paths.SettingsFile))
            {
                Current = new MihiraSettings();
                await SaveAsync(cancellationToken).ConfigureAwait(false);
                return (true, "已创建默认设置。");
            }

            var json = await _fs.ReadAllTextAsync(_paths.SettingsFile, cancellationToken).ConfigureAwait(false);
            var settings = JsonSerializer.Deserialize<MihiraSettings>(json, JsonOptions) ?? new MihiraSettings();
            Current = settings;
            return (true, "设置已加载。");
        }
        catch (OperationCanceledException)
        {
            return (false, "操作已取消。");
        }
        catch (Exception ex)
        {
            Current = new MihiraSettings();
            return (false, $"加载设置失败：{ex.Message}");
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
            var json = JsonSerializer.Serialize(Current, JsonOptions);
            await _fs.WriteAllTextAsync(_paths.SettingsFile, json, cancellationToken).ConfigureAwait(false);
            return (true, "设置已保存。");
        }
        catch (OperationCanceledException)
        {
            return (false, "操作已取消。");
        }
        catch (Exception ex)
        {
            return (false, $"保存设置失败：{ex.Message}");
        }
        finally
        {
            _gate.Release();
        }
    }
}

