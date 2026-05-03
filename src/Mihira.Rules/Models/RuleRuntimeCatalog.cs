namespace Mihira.Rules.Models;

/// <summary>
/// Rules 运行时目录。
/// </summary>
public sealed class RuleRuntimeCatalog
{
    public required RuleProviderRuntimeCatalog Providers { get; init; }
    public required IReadOnlyDictionary<string, IReadOnlyList<RuleNode>> SubRules { get; init; }
    public required IReadOnlyList<RuleNode> TopLevelRules { get; init; }
}

public sealed class RuleProviderRuntimeCatalog
{
    public required IReadOnlyDictionary<string, RuleProviderRuntimeNode> Providers { get; init; }
}

public sealed class RuleProviderRuntimeNode
{
    public required string Name { get; init; }
    public required string Behavior { get; init; }
    public required string Format { get; init; }
    public required RuleProviderStrategyPlan StrategyPlan { get; init; }
    public required RuleProviderBindingPlan BindingPlan { get; init; }
    public required IReadOnlyList<string> InlinePayload { get; init; }
    public IReadOnlyList<string> DomainEntries { get; init; } = [];
    public IReadOnlyList<string> IpCidrEntries { get; init; } = [];
    public IReadOnlyList<RuleNode> ClassicalRuleNodes { get; init; } = [];
}

public sealed class RuleProviderStrategyPlan
{
    public required RuleProviderStrategyKind Kind { get; init; }
    public required bool SupportsMrs { get; init; }
    public required bool UsesParseRuleCallback { get; init; }
    public required bool IsInlineBootstrapped { get; init; }
    public required IReadOnlyList<RuleKind> UnsupportedRuleKinds { get; init; }
}

public enum RuleProviderStrategyKind
{
    Domain,
    IpCidr,
    Classical,
}

public sealed class RuleProviderBindingPlan
{
    public required bool RequiresRuleUpdateCallback { get; init; }
    public required bool SupportsFetcherLifecycle { get; init; }
    public required bool SupportsInlineLifecycle { get; init; }
    public required bool RebuildsStrategyOnUpdate { get; init; }
}
