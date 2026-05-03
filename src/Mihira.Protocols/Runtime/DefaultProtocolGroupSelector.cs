using Mihira.Protocols.Models;
using Mihira.Core.Observability;
using System.Collections.Concurrent;

namespace Mihira.Protocols.Runtime;

/// <summary>
/// 最小 protocol group 选择器。
/// <para>
/// 当前阶段支持：
/// `select` / `fallback` / `url-test` -> 取首个可用候选；
/// `load-balance` -> 简单轮询。
/// </para>
/// </summary>
public sealed class DefaultProtocolGroupSelector : IProtocolGroupSelector
{
    private readonly ConcurrentDictionary<string, int> _roundRobinCounters = new(StringComparer.OrdinalIgnoreCase);
    private readonly IProtocolGroupStateStore _stateStore;
    private readonly IRuntimeEventSink _eventSink;

    public DefaultProtocolGroupSelector(IProtocolGroupStateStore? stateStore = null, IRuntimeEventSink? eventSink = null)
    {
        _stateStore = stateStore ?? new InMemoryProtocolGroupStateStore();
        _eventSink = eventSink ?? NullRuntimeEventSink.Instance;
    }

    public ProtocolGroupSelectionResult Select(
        ProtocolGroupNode group,
        ProtocolRuntimeCatalog catalog,
        string? traceId = null,
        IReadOnlyDictionary<string, string>? attributes = null)
    {
        var candidates = group.Proxies
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Where(name => catalog.Outbounds.ContainsKey(name) || catalog.Groups.ContainsKey(name))
            .ToArray();

        if (candidates.Length == 0)
        {
            throw new InvalidOperationException($"Protocol group is empty: {group.Name}");
        }

        var strategy = NormalizeStrategy(group.Type);
        var state = PrepareState(group.Name, candidates);
        var healthyCandidates = candidates.Where(name => state.Members[name].IsHealthy).ToArray();

        var selected = strategy switch
        {
            "load-balance" => SelectRoundRobin(group.Name, healthyCandidates.Length > 0 ? healthyCandidates : candidates),
            "fallback" => SelectFirstHealthyOrDefault(healthyCandidates, candidates),
            "url-test" => SelectLowestLatencyOrDefault(state, healthyCandidates, candidates),
            _ => SelectPreferredOrDefault(state, healthyCandidates, candidates),
        };
        _stateStore.ReportSelection(
            group.Name,
            strategy,
            selected,
            DateTimeOffset.UtcNow,
            candidates.Length,
            healthyCandidates.Length);

        var result = new ProtocolGroupSelectionResult
        {
            TraceId = traceId,
            GroupName = group.Name,
            Strategy = strategy,
            SelectedOutboundName = selected,
            CandidateOutbounds = candidates,
            Attributes = MergeAttributes(
                attributes,
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    [RuntimeEventAttributeKeys.Group] = group.Name,
                    [RuntimeEventAttributeKeys.GroupStrategy] = strategy,
                    [RuntimeEventAttributeKeys.GroupSelectedOutbound] = selected,
                    [RuntimeEventAttributeKeys.GroupCandidateCount] = candidates.Length.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    [RuntimeEventAttributeKeys.GroupHealthyCandidateCount] = healthyCandidates.Length.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    [RuntimeEventAttributeKeys.GroupLastSelectedOutbound] = state.LastSelectedOutboundName ?? string.Empty,
                }),
        };

        _eventSink.Publish(new RuntimeEvent
        {
            Name = RuntimeEventNames.GroupSelected,
            TraceId = result.TraceId,
            Attributes = result.Attributes,
        });

        return result;
    }

    private string SelectRoundRobin(string groupName, IReadOnlyList<string> candidates)
    {
        var index = _roundRobinCounters.AddOrUpdate(groupName, 0, (_, current) => unchecked(current + 1));
        return candidates[Math.Abs(index) % candidates.Count];
    }

    private static string NormalizeStrategy(string type)
        => string.IsNullOrWhiteSpace(type) ? "select" : type.Trim().ToLowerInvariant();

    private static IReadOnlyDictionary<string, string> MergeAttributes(
        IReadOnlyDictionary<string, string>? left,
        IReadOnlyDictionary<string, string>? right)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (left is not null)
        {
            foreach (var (key, value) in left)
            {
                result[key] = value;
            }
        }

        if (right is not null)
        {
            foreach (var (key, value) in right)
            {
                result[key] = value;
            }
        }

        return result;
    }

    private ProtocolGroupRuntimeState PrepareState(string groupName, IReadOnlyList<string> candidates)
    {
        var state = _stateStore.GetOrCreate(groupName);
        foreach (var candidate in candidates)
        {
            if (!state.Members.ContainsKey(candidate))
            {
                state.Members[candidate] = new ProtocolGroupMemberState();
            }
        }

        return state;
    }

    private static string SelectFirstHealthyOrDefault(IReadOnlyList<string> healthyCandidates, IReadOnlyList<string> allCandidates)
        => healthyCandidates.Count > 0 ? healthyCandidates[0] : allCandidates[0];

    private static string SelectPreferredOrDefault(
        ProtocolGroupRuntimeState state,
        IReadOnlyList<string> healthyCandidates,
        IReadOnlyList<string> allCandidates)
    {
        if (!string.IsNullOrWhiteSpace(state.PreferredOutboundName)
            && allCandidates.Contains(state.PreferredOutboundName, StringComparer.OrdinalIgnoreCase))
        {
            return state.PreferredOutboundName;
        }

        return SelectFirstHealthyOrDefault(healthyCandidates, allCandidates);
    }

    private static string SelectLowestLatencyOrDefault(
        ProtocolGroupRuntimeState state,
        IReadOnlyList<string> healthyCandidates,
        IReadOnlyList<string> allCandidates)
    {
        var pool = healthyCandidates.Count > 0 ? healthyCandidates : allCandidates;
        return pool
            .OrderBy(name => state.Members.TryGetValue(name, out var member) ? member.LastLatencyMs ?? long.MaxValue : long.MaxValue)
            .First();
    }
}
