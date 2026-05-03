using Mihira.Config.Exceptions;
using Mihira.Config.Models.Raw;
using Mihira.Config.Models.Runtime;

namespace Mihira.Config.Compatibility;

/// <summary>
/// 迁移自 Mihomo `parseListeners` + `listener.ParseListener` 的 Config 阶段“目录化”实现。
/// <para>
/// 当前阶段只承担结构性语义（字段存在性/去重/保留原始映射），不创建真实监听器实例；
/// 真实运行时 Listener 实现将在 Network/Host 阶段完成。
/// </para>
/// </summary>
internal static class MihomoListenerCatalogParser
{
    public static ListenerCatalogConfig Parse(MihomoRawConfig raw)
    {
        var definitions = new Dictionary<string, ListenerDefinitionConfig>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < raw.Listeners.Count; index++)
        {
            var mapping = raw.Listeners[index];

            var type = GetOptionalString(mapping, "type");
            if (string.IsNullOrWhiteSpace(type))
            {
                // 对齐 Mihomo：ParseListener 返回 "missing type"，parseListeners 外层包装 "proxy %d: %w"
                throw new MihiraConfigException("CONFIG_LISTENER_MISSING_TYPE", $"proxy {index}: missing type");
            }

            var name = GetOptionalString(mapping, "name");
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new MihiraConfigException("CONFIG_LISTENER_MISSING_NAME", $"proxy {index}: missing name");
            }

            if (definitions.ContainsKey(name))
            {
                throw new MihiraConfigException("CONFIG_LISTENER_DUPLICATE_NAME", $"listener {name} is the duplicate name");
            }

            definitions[name] = new ListenerDefinitionConfig
            {
                Name = name,
                Type = type,
                Listen = GetOptionalString(mapping, "listen") ?? string.Empty,
                RawMapping = CloneDictionary(mapping),
            };
        }

        return new ListenerCatalogConfig { Definitions = definitions };
    }

    private static string? GetOptionalString(IReadOnlyDictionary<string, object?> mapping, string key)
        => mapping.TryGetValue(key, out var value) ? Convert.ToString(value) : null;

    private static Dictionary<string, object?> CloneDictionary(IReadOnlyDictionary<string, object?> source)
        => source.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);
}

