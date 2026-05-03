using Mihira.Config.Loaders;
using Mihira.Config.Models.Runtime;
using Mihira.Config.Snapshots;
using Mihira.Core.Config;

namespace Mihira.Host;

/// <summary>
/// Host 侧配置文件加载骨架。
/// </summary>
internal static class HostConfigLoader
{
    public static HostLoadedConfig LoadFromPath(string configPath)
    {
        if (string.IsNullOrWhiteSpace(configPath))
        {
            throw new ArgumentException("配置文件路径不能为空。", nameof(configPath));
        }

        var fullPath = NormalizePath(configPath);
        var rawText = ReadRawText(fullPath);
        var formatHint = ResolveFormatHint(fullPath);
        var loader = new MihomoCompatibleConfigLoader();
        var snapshot = loader.LoadFromText(rawText, formatHint);
        var mihomoSnapshot = snapshot as MihomoConfigSnapshot
            ?? throw new InvalidOperationException("配置快照类型不受支持。");

        return new HostLoadedConfig
        {
            Path = fullPath,
            Snapshot = mihomoSnapshot,
            Config = mihomoSnapshot.ConfigModel,
        };
    }

    internal static string NormalizePath(string configPath)
    {
        var fullPath = Path.GetFullPath(configPath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("配置文件不存在。", fullPath);
        }

        return fullPath;
    }

    internal static string ReadRawText(string fullPath)
        => File.ReadAllText(fullPath);

    internal static string ResolveFormatHint(string path)
    {
        var extension = Path.GetExtension(path);
        return extension.ToLowerInvariant() switch
        {
            ".json" => "json",
            ".yaml" or ".yml" => "yaml",
            _ => "yaml",
        };
    }
}

internal sealed class HostLoadedConfig
{
    public required string Path { get; init; }
    public required IConfigSnapshot Snapshot { get; init; }
    public required MihomoConfigModel Config { get; init; }
}
