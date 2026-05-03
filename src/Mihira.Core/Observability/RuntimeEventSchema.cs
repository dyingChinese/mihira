namespace Mihira.Core.Observability;

/// <summary>
/// 统一运行期事件 schema 常量。
/// </summary>
public static class RuntimeEventNames
{
    public const string RuleMatched = "rule.matched";
    public const string RuleDecisionApplied = "rule.decision.applied";
    public const string GroupSelected = "group.selected";
    public const string DispatchStarted = "dispatch.started";
    public const string DispatchCancelled = "dispatch.cancelled";
    public const string DispatchFailed = "dispatch.failed";
    public const string ProtocolConnectCompleted = "protocol.connect.completed";
    public const string ForwardStarted = "forward.started";
    public const string ForwardCompleted = "forward.completed";
    public const string ForwardCancelled = "forward.cancelled";
    public const string ForwardFailed = "forward.failed";
}

/// <summary>
/// 统一运行期事件 attribute key 常量。
/// </summary>
public static class RuntimeEventAttributeKeys
{
    public const string TraceId = "traceId";
    public const string Outbound = "outbound";
    public const string SelectedOutboundName = "selectedOutboundName";
    public const string Protocol = "protocol";
    public const string DestinationHost = "destinationHost";
    public const string DestinationPort = "destinationPort";
    public const string RuleKind = "ruleKind";
    public const string OriginalText = "originalText";
    public const string Group = "group";
    public const string GroupStrategy = "groupStrategy";
    public const string GroupSelectedOutbound = "groupSelectedOutbound";
    public const string GroupCandidateCount = "groupCandidateCount";
    public const string GroupHealthyCandidateCount = "groupHealthyCandidateCount";
    public const string GroupLastSelectedOutbound = "groupLastSelectedOutbound";
    public const string ErrorType = "errorType";
}

