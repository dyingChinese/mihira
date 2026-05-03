namespace Mihira.Protocols.Runtime;

/// <summary>
/// protocol group 运行期状态仓库。
/// </summary>
public interface IProtocolGroupStateStore
{
    ProtocolGroupRuntimeState GetOrCreate(string groupName);
    void ReportSelection(
        string groupName,
        string strategy,
        string outboundName,
        DateTimeOffset selectedAt,
        int candidateCount,
        int healthyCandidateCount);
}

public sealed class ProtocolGroupRuntimeState
{
    public required string GroupName { get; init; }
    public string? PreferredOutboundName { get; set; }
    public string? LastSelectedOutboundName { get; set; }
    public DateTimeOffset? LastSelectedAt { get; set; }
    public string? LastStrategy { get; set; }
    public int SelectionCount { get; set; }
    public int LastCandidateCount { get; set; }
    public int LastHealthyCandidateCount { get; set; }
    public required IDictionary<string, ProtocolGroupMemberState> Members { get; init; }
}

public sealed class ProtocolGroupMemberState
{
    public bool IsHealthy { get; set; } = true;
    public long? LastLatencyMs { get; set; }
    public DateTimeOffset? LastCheckedAt { get; set; }
}
