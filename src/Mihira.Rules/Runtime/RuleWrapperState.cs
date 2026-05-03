using Mihira.Rules.Models;

namespace Mihira.Rules.Runtime;

/// <summary>
/// 对齐 Mihomo `RuleWrapper` 的统计/禁用包装骨架。
/// <para>
/// 当前阶段不执行真实 Match，只提供状态容器，供后续规则执行器接入。
/// </para>
/// </summary>
public sealed class RuleWrapperState
{
    private long _evaluationCount;
    private long _hitCount;
    private long _missCount;

    public RuleWrapperState(
        RuleNode rule,
        RuleWrapperScope scope = RuleWrapperScope.TopLevel,
        string? scopeName = null,
        int order = 0)
    {
        Rule = rule;
        Scope = scope;
        ScopeName = scopeName;
        Order = order;
    }

    public RuleNode Rule { get; }

    public RuleWrapperScope Scope { get; }

    public string? ScopeName { get; }

    public int Order { get; }

    public bool Disabled { get; private set; }

    public long EvaluationCount => Interlocked.Read(ref _evaluationCount);

    public long HitCount => Interlocked.Read(ref _hitCount);

    public long MissCount => Interlocked.Read(ref _missCount);

    public DateTimeOffset? EvaluatedAt { get; private set; }

    public DateTimeOffset? HitAt { get; private set; }

    public DateTimeOffset? MissAt { get; private set; }

    public string? LastTraceId { get; private set; }

    public string? LastSelectedOutboundName { get; private set; }

    public string? LastPolicyName { get; private set; }

    public void SetDisabled(bool value) => Disabled = value;

    public void Hit(RuleDecision? decision = null)
    {
        RecordEvaluation();
        Interlocked.Increment(ref _hitCount);
        HitAt = DateTimeOffset.UtcNow;
        if (decision is not null)
        {
            LastTraceId = decision.TraceId;
            LastSelectedOutboundName = decision.SelectedOutboundName;
            LastPolicyName = decision.PolicyName;
        }
    }

    public void Miss()
    {
        RecordEvaluation();
        Interlocked.Increment(ref _missCount);
        MissAt = DateTimeOffset.UtcNow;
    }

    private void RecordEvaluation()
    {
        Interlocked.Increment(ref _evaluationCount);
        EvaluatedAt = DateTimeOffset.UtcNow;
    }
}

public enum RuleWrapperScope
{
    TopLevel,
    SubRule,
}
