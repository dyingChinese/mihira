using System.Text.Json;
using YamlDotNet.Serialization;

namespace Mihira.Config.Parsing;

/// <summary>
/// 将 YAML / JSON 文本转换为统一的“规范化对象树”：
/// <list type="bullet">
/// <item><description><see cref="Dictionary{TKey,TValue}"/>：对象</description></item>
/// <item><description><see cref="List{T}"/>：数组</description></item>
/// <item><description>string / long / double / bool / null：标量</description></item>
/// </list>
/// </summary>
internal static class NormalizedConfigTreeParser
{
    public static Dictionary<string, object?> Parse(string rawText, string format)
    {
        if (string.Equals(format, "json", StringComparison.OrdinalIgnoreCase))
        {
            using var doc = JsonDocument.Parse(rawText);
            return AsObject(NormalizeJsonElement(doc.RootElement));
        }

        var deserializer = new DeserializerBuilder().Build();
        var yamlObject = deserializer.Deserialize(new StringReader(rawText));
        return AsObject(NormalizeYamlObject(yamlObject));
    }

    private static Dictionary<string, object?> AsObject(object? value)
    {
        return value as Dictionary<string, object?>
               ?? throw new InvalidOperationException("配置根节点必须是对象。");
    }

    private static object? NormalizeJsonElement(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Object => element.EnumerateObject()
                .ToDictionary(
                    pair => pair.Name,
                    pair => NormalizeJsonElement(pair.Value),
                    StringComparer.OrdinalIgnoreCase),
            JsonValueKind.Array => element.EnumerateArray()
                .Select(NormalizeJsonElement)
                .ToList(),
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number when element.TryGetInt64(out var i) => i,
            JsonValueKind.Number => element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            _ => element.ToString(),
        };
    }

    private static object? NormalizeYamlObject(object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value is Dictionary<object, object> objectDict)
        {
            return objectDict.ToDictionary(
                pair => Convert.ToString(pair.Key) ?? string.Empty,
                pair => NormalizeYamlObject(pair.Value),
                StringComparer.OrdinalIgnoreCase);
        }

        if (value is IDictionary<object, object?> objectNullableDict)
        {
            return objectNullableDict.ToDictionary(
                pair => Convert.ToString(pair.Key) ?? string.Empty,
                pair => NormalizeYamlObject(pair.Value),
                StringComparer.OrdinalIgnoreCase);
        }

        if (value is Dictionary<string, object?> stringDict)
        {
            return stringDict.ToDictionary(
                pair => pair.Key,
                pair => NormalizeYamlObject(pair.Value),
                StringComparer.OrdinalIgnoreCase);
        }

        if (value is IEnumerable<object> list && value is not string)
        {
            return list.Select(NormalizeYamlObject).ToList();
        }

        return value;
    }
}

