namespace Mihira.Rules.Models;

/// <summary>
/// Rules 模块内部的规则节点抽象。
/// <para>
/// 当前阶段用于承接 Mihomo `rules.ParseRule` 的类型分发与结构表达；
/// 后续再逐步补齐实际匹配逻辑。
/// </para>
/// </summary>
public abstract class RuleNode
{
    public required RuleKind Kind { get; init; }
    public required string Adapter { get; init; }
    public required string Payload { get; init; }
    public required string OriginalText { get; init; }
    public required IReadOnlyList<string> Parameters { get; init; }
    public required IReadOnlyList<string> ProviderNames { get; init; }
}

/// <summary>
/// 原子规则：DOMAIN / GEOIP / PORT / PROCESS / MATCH 等。
/// </summary>
public sealed class AtomicRuleNode : RuleNode
{
    public required AtomicRuleSemantics Semantics { get; init; }
}

/// <summary>
/// 基于地址/地理数据的规则节点。
/// </summary>
public sealed class AddressRuleNode : RuleNode
{
    public required bool IsSourceScope { get; init; }
    public required bool NoResolveIp { get; init; }
    public required bool RequiresGeoData { get; init; }
    public required bool RequiresMmdb { get; init; }
    public required string NormalizedPayload { get; init; }
}

/// <summary>
/// 进程相关规则节点。
/// </summary>
public sealed class ProcessRuleNode : RuleNode
{
    public required bool RequiresProcessLookup { get; init; }
    public required bool IsRegex { get; init; }
    public required bool IsWildcard { get; init; }
}

/// <summary>
/// 端口/DSCP/UID 等范围类规则节点。
/// </summary>
public sealed class RangeRuleNode : RuleNode
{
    public required IReadOnlyList<NumericRange> Ranges { get; init; }
}

/// <summary>
/// 入站相关规则节点。
/// </summary>
public sealed class InboundRuleNode : RuleNode
{
    public required IReadOnlyList<string> Values { get; init; }
    public required string NormalizedPayload { get; init; }
}

/// <summary>
/// 网络类型规则节点。
/// </summary>
public sealed class NetworkRuleNode : RuleNode
{
    public required string NormalizedNetwork { get; init; }
}

/// <summary>
/// RuleSet 引用节点：对齐 Mihomo `rules/provider.RuleSet`。
/// </summary>
public sealed class RuleSetReferenceNode : RuleNode
{
    public required string RuleProviderName { get; init; }
    public required bool IsSourceMode { get; init; }
    public required bool NoResolveIp { get; init; }
    public RuleProviderRuntimeNode? Provider { get; init; }
}

/// <summary>
/// 逻辑节点：AND / OR / NOT / SUB-RULE。
/// </summary>
public sealed class LogicRuleNode : RuleNode
{
    public required string Expression { get; init; }
    public required IReadOnlyList<string> ChildRuleExpressions { get; init; }
    public required IReadOnlyList<RuleNode> ChildNodes { get; init; }

    /// <summary>
    /// 仅 `SUB-RULE` 使用：指向子规则目录名（在 Config 阶段已保证存在）。
    /// </summary>
    public string? SubRuleName { get; init; }
}

/// <summary>
/// 原子规则的运行时语义注解。
/// </summary>
public sealed class AtomicRuleSemantics
{
    public required bool IsSourceScope { get; init; }
    public required bool NoResolveIp { get; init; }
    public required bool RequiresResolveIp { get; init; }
    public required bool RequiresProcessLookup { get; init; }
    public required bool RequiresGeoData { get; init; }
    public required bool RequiresMmdb { get; init; }
    public required bool IsRegexPayload { get; init; }
    public required bool IsWildcardPayload { get; init; }
    public required bool IsRangePayload { get; init; }
    public required string? NormalizedPayload { get; init; }
    public required IReadOnlyList<string> DependencyKeys { get; init; }
}

public sealed class NumericRange
{
    public required ulong Start { get; init; }
    public required ulong End { get; init; }
}
