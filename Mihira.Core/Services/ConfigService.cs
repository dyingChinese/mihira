using Mihira.Core.Config;
using Mihira.Infrastructure.Abstractions;

namespace Mihira.Core.Services;

public sealed class ConfigService
{
    private readonly IAppPaths _paths;
    private readonly IFileSystem _fs;

    public ConfigService(IAppPaths paths, IFileSystem fs)
    {
        _paths = paths;
        _fs = fs;
    }

    public async Task<(bool Success, string Message)> EnsureDefaultConfigAsync(CancellationToken cancellationToken)
    {
        try
        {
            _paths.EnsureCreated();
            if (_fs.FileExists(_paths.DefaultConfigFile))
                return (true, "默认配置已存在。");

            var yaml =
                "mixed-port: 7890\n" +
                "mode: rule\n" +
                "log-level: info\n" +
                "dns:\n" +
                "  enable: false\n";

            await _fs.WriteAllTextAsync(_paths.DefaultConfigFile, yaml, cancellationToken).ConfigureAwait(false);
            return (true, "已创建默认配置。");
        }
        catch (OperationCanceledException)
        {
            return (false, "操作已取消。");
        }
        catch (Exception ex)
        {
            return (false, $"创建默认配置失败：{ex.Message}");
        }
    }

    public async Task<(bool Success, string Message, MihomoConfigDocument? Doc)> LoadAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path))
                return (false, "配置路径为空。", null);
            if (!_fs.FileExists(path))
                return (false, "配置文件不存在。", null);

            var yaml = await _fs.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            var doc = MihomoConfigDocument.FromYaml(yaml);
            var (ok, msg) = MihomoConfigValidator.校验(doc);
            if (!ok)
                return (false, msg, doc);

            return (true, "配置已加载。", doc);
        }
        catch (OperationCanceledException)
        {
            return (false, "操作已取消。", null);
        }
        catch (Exception ex)
        {
            return (false, $"加载配置失败：{ex.Message}", null);
        }
    }

    public async Task<(bool Success, string Message)> SaveAsync(string path, MihomoConfigDocument doc, int backupKeepCount, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path))
                return (false, "配置路径为空。");

            var (ok, msg) = MihomoConfigValidator.校验(doc);
            if (!ok)
                return (false, msg);

            _paths.EnsureCreated();
            if (_fs.FileExists(path))
                await CreateBackupAsync(path, backupKeepCount, cancellationToken).ConfigureAwait(false);

            var yaml = doc.ToYaml();
            await _fs.WriteAllTextAsync(path, yaml, cancellationToken).ConfigureAwait(false);
            return (true, "配置已保存。");
        }
        catch (OperationCanceledException)
        {
            return (false, "操作已取消。");
        }
        catch (Exception ex)
        {
            return (false, $"保存配置失败：{ex.Message}");
        }
    }

    public async Task<(bool Success, string Message, string? RestoredPath)> RestoreLatestBackupAsync(string originalPath, CancellationToken cancellationToken)
    {
        try
        {
            _paths.EnsureCreated();
            var fileName = Path.GetFileName(originalPath);
            var prefix = $"{fileName}.";
            var backups = _fs.EnumerateFiles(_paths.BackupsDir, $"{fileName}.*.bak")
                .OrderByDescending(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (backups.Count == 0)
                return (false, "没有可用的备份。", null);

            var latest = backups[0];
            await _fs.CopyFileAsync(latest, originalPath, overwrite: true, cancellationToken).ConfigureAwait(false);
            return (true, "已还原最近的备份。", originalPath);
        }
        catch (OperationCanceledException)
        {
            return (false, "操作已取消。", null);
        }
        catch (Exception ex)
        {
            return (false, $"还原备份失败：{ex.Message}", null);
        }
    }

    private async Task CreateBackupAsync(string originalPath, int keepCount, CancellationToken cancellationToken)
    {
        _paths.EnsureCreated();
        var fileName = Path.GetFileName(originalPath);
        var stamp = DateTimeOffset.Now.ToString("yyyyMMdd_HHmmss");
        var backupPath = Path.Combine(_paths.BackupsDir, $"{fileName}.{stamp}.bak");
        await _fs.CopyFileAsync(originalPath, backupPath, overwrite: false, cancellationToken).ConfigureAwait(false);

        if (keepCount <= 0)
            keepCount = 1;

        var backups = _fs.EnumerateFiles(_paths.BackupsDir, $"{fileName}.*.bak")
            .OrderByDescending(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

        for (var i = keepCount; i < backups.Count; i++)
            _fs.DeleteFile(backups[i]);
    }
}

