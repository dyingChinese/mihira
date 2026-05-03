using System.Collections.Concurrent;

namespace Mihira.Protocols.Runtime;

/// <summary>
/// 最小内存版 group 状态仓库。
/// </summary>
public sealed class InMemoryProtocolGroupStateStore : IProtocolGroupStateStore
{
    private readonly ConcurrentDictionary<string, ProtocolGroupRuntimeState> _states = new(StringComparer.OrdinalIgnoreCase);

    public ProtocolGroupRuntimeState GetOrCreate(string groupName)
        => _states.GetOrAdd(
            groupName,
            name => new ProtocolGroupRuntimeState
            {
                GroupName = name,
                Members = new ConcurrentDictionary<string, ProtocolGroupMemberState>(StringComparer.OrdinalIgnoreCase),
            });

    public void ReportSelection(
        string groupName,
        string strategy,
        string outboundName,
        DateTimeOffset selectedAt,
        int candidateCount,
        int healthyCandidateCount)
    {
        var state = GetOrCreate(groupName);
        state.SelectionCount++;
        state.LastStrategy = strategy;
        state.LastSelectedOutboundName = outboundName;
        state.LastSelectedAt = selectedAt;
        state.LastCandidateCount = candidateCount;
        state.LastHealthyCandidateCount = healthyCandidateCount;
    }
}
