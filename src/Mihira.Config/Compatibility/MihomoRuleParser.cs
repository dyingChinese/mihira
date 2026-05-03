using Mihira.Config.Exceptions;
using Mihira.Config.Models.Runtime;

namespace Mihira.Config.Compatibility;

/// <summary>
/// 迁移自 Mihomo `rules/common.ParseRulePayload` 的规则字符串解析器。
/// </summary>
internal static class MihomoRuleParser
{
    public static ParsedRuleDraft ParseRulePayload(string ruleRaw, bool needTarget, int index, string formatScope)
    {
        var item = ruleRaw.Split(',').Select(x => x.Trim()).ToArray();
        if (item.Length == 0 || string.IsNullOrWhiteSpace(item[0]))
        {
            throw new MihiraConfigException(
                "CONFIG_RULE_FORMAT_INVALID",
                $"{formatScope}[{index}] [{ruleRaw}] error: format invalid");
        }

        var type = item[0].ToUpperInvariant();
        string payload = string.Empty;
        string target = string.Empty;
        List<string> parameters = [];

        if (item.Length > 1)
        {
            switch (type)
            {
                case "MATCH":
                    target = item[1];
                    break;
                case "NOT":
                case "OR":
                case "AND":
                case "SUB-RULE":
                case "DOMAIN-REGEX":
                case "PROCESS-NAME-REGEX":
                case "PROCESS-PATH-REGEX":
                    if (needTarget)
                    {
                        var l = item.Length;
                        target = item[l - 1];
                        item = item.Take(l - 1).ToArray();
                    }
                    payload = string.Join(",", item.Skip(1));
                    break;
                default:
                    payload = item[1];
                    if (item.Length > 2)
                    {
                        if (needTarget)
                        {
                            target = item[2];
                            if (item.Length > 3)
                            {
                                parameters = item.Skip(3).ToList();
                            }
                        }
                        else
                        {
                            parameters = item.Skip(2).ToList();
                        }
                    }
                    break;
            }
        }

        return new ParsedRuleDraft
        {
            RawText = ruleRaw,
            Index = index,
            FormatScope = formatScope,
            Type = type,
            Payload = payload,
            Target = target,
            Parameters = parameters,
        };
    }

    public static IReadOnlyList<string> InferProviderNames(ParsedRuleDraft rule)
    {
        if (string.Equals(rule.Type, "RULE-SET", StringComparison.Ordinal))
        {
            return [rule.Payload];
        }

        return [];
    }

    public sealed class ParsedRuleDraft
    {
        public required string RawText { get; init; }
        public required int Index { get; init; }
        public required string FormatScope { get; init; }
        public required string Type { get; init; }
        public required string Payload { get; init; }
        public required string Target { get; init; }
        public required IReadOnlyList<string> Parameters { get; init; }
    }
}

