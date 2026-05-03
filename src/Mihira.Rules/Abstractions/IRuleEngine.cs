using Mihira.Protocols.Abstractions;

namespace Mihira.Rules.Abstractions;

/// <summary>
/// 规则引擎（责任链模式：多条规则链式匹配，首个命中者产出动作）。
/// </summary>
public interface IRuleEngine
{
    ValueTask<RuleDecision> EvaluateAsync(RuleInput input, CancellationToken cancellationToken);
}

public sealed class RuleInput
{
    public string? TraceId { get; init; }
    public IReadOnlyDictionary<string, string>? Attributes { get; init; }
    public string? SourceIp { get; init; }
    public string? SourceCountryCode { get; init; }
    public long? SourceAsn { get; init; }
    public int? SourcePort { get; init; }
    public required string DestinationHost { get; init; }
    public string? DestinationIp { get; init; }
    public string? DestinationCountryCode { get; init; }
    public long? DestinationAsn { get; init; }
    public IReadOnlyList<string>? DestinationGeoSiteTags { get; init; }
    public required int DestinationPort { get; init; }
    public required string Network { get; init; } // tcp/udp
    public string? SourceTag { get; init; }
    public int? InboundPort { get; init; }
    public string? InboundName { get; init; }
    public string? InboundType { get; init; }
    public string? InboundUser { get; init; }
    public ulong? UserId { get; init; }
    public ulong? Dscp { get; init; }
    public string? ProcessName { get; init; }
    public string? ProcessPath { get; init; }
}

public sealed record RuleDecision(
    string PolicyName,
    string? SelectedOutboundName,
    ProtocolDescriptor? OutboundProtocol,
    IReadOnlyDictionary<string, string>? Attributes,
    string? TraceId = null);
