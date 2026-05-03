using Mihira.Config.Abstractions;
using Mihira.Config.Compatibility;
using Mihira.Config.Exceptions;
using Mihira.Config.Parsing;
using Mihira.Config.Snapshots;
using Mihira.Core.Config;

namespace Mihira.Config.Loaders;

/// <summary>
/// Mihomo 兼容配置加载器。
/// <para>
/// 逻辑对齐顺序：
/// 1. 创建默认 RawConfig
/// 2. 解析 YAML/JSON 为规范化对象树
/// 3. 覆盖到默认 RawConfig
/// 4. 映射为运行时 ConfigModel
/// </para>
/// </summary>
public sealed class MihomoCompatibleConfigLoader : IConfigLoader
{
    public IConfigSnapshot LoadFromText(string rawText, string formatHint)
    {
        if (string.IsNullOrWhiteSpace(rawText))
        {
            throw new MihiraConfigException("CONFIG_EMPTY", "配置文本不能为空。");
        }

        var format = NormalizeFormat(formatHint, rawText);

        try
        {
            var root = NormalizedConfigTreeParser.Parse(rawText, format);
            var rawConfig = MihomoConfigDefaults.Create();
            MihomoConfigOverlay.Apply(rawConfig, root);
            var model = MihomoConfigMapper.Map(rawConfig);

            return new MihomoConfigSnapshot
            {
                RawText = rawText,
                Format = format,
                LoadedAt = DateTimeOffset.UtcNow,
                RawConfig = rawConfig,
                ConfigModel = model,
                DeferredPlan = model.DeferredPlan,
            };
        }
        catch (MihiraConfigException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new MihiraConfigException(
                "CONFIG_LOAD_FAILED",
                $"配置加载失败：{ex.Message}",
                new Dictionary<string, object?> { ["format"] = format },
                ex);
        }
    }

    private static string NormalizeFormat(string formatHint, string rawText)
    {
        if (string.Equals(formatHint, "yaml", StringComparison.OrdinalIgnoreCase)
            || string.Equals(formatHint, "yml", StringComparison.OrdinalIgnoreCase))
        {
            return "yaml";
        }

        if (string.Equals(formatHint, "json", StringComparison.OrdinalIgnoreCase))
        {
            return "json";
        }

        foreach (var ch in rawText)
        {
            if (char.IsWhiteSpace(ch))
            {
                continue;
            }

            return ch == '{' || ch == '[' ? "json" : "yaml";
        }

        return "yaml";
    }
}
