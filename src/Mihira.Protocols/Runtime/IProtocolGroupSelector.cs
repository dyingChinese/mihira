using Mihira.Protocols.Models;

namespace Mihira.Protocols.Runtime;

/// <summary>
/// protocol group 选择器。
/// </summary>
public interface IProtocolGroupSelector
{
    ProtocolGroupSelectionResult Select(
        ProtocolGroupNode group,
        ProtocolRuntimeCatalog catalog,
        string? traceId = null,
        IReadOnlyDictionary<string, string>? attributes = null);
}

public sealed class ProtocolGroupSelectionResult
{
    public string? TraceId { get; init; }
    public required string GroupName { get; init; }
    public required string Strategy { get; init; }
    public required string SelectedOutboundName { get; init; }
    public required IReadOnlyList<string> CandidateOutbounds { get; init; }
    public IReadOnlyDictionary<string, string>? Attributes { get; init; }
}
