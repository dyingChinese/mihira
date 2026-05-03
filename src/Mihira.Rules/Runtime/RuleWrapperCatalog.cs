using Mihira.Rules.Models;

namespace Mihira.Rules.Runtime;

/// <summary>
/// 顶层规则与子规则的包装目录。
/// <para>
/// 对齐 Mihomo `wrapper.NewRuleWrapper` 的批量包装入口，但当前仅构建状态容器。
/// </para>
/// </summary>
public sealed class RuleWrapperCatalog
{
    public required IReadOnlyDictionary<string, IReadOnlyList<RuleWrapperState>> SubRules { get; init; }
    public required IReadOnlyList<RuleWrapperState> TopLevelRules { get; init; }
}

public static class RuleWrapperCatalogBuilder
{
    public static RuleWrapperCatalog Build(RuleRuntimeCatalog runtimeCatalog)
    {
        return new RuleWrapperCatalog
        {
            SubRules = runtimeCatalog.SubRules.ToDictionary(
                pair => pair.Key,
                pair => (IReadOnlyList<RuleWrapperState>)pair.Value
                    .Select((rule, index) => new RuleWrapperState(rule, RuleWrapperScope.SubRule, pair.Key, index))
                    .ToList(),
                StringComparer.OrdinalIgnoreCase),
            TopLevelRules = runtimeCatalog.TopLevelRules
                .Select((rule, index) => new RuleWrapperState(rule, RuleWrapperScope.TopLevel, null, index))
                .ToList(),
        };
    }
}
