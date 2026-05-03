using Mihira.Protocols.Abstractions;
using Mihira.Protocols.Models;

namespace Mihira.Protocols.Runtime;

/// <summary>
/// outbound 选择结果。
/// </summary>
public sealed class ProtocolSelectionResult
{
    public required string Name { get; init; }
    public required bool IsBuiltin { get; init; }
    public required bool IsGroup { get; init; }
    public required ProtocolDescriptor? Descriptor { get; init; }
    public required OutboundProtocolNode? Outbound { get; init; }
    public required ProtocolGroupNode? Group { get; init; }
    public required IReadOnlyList<string> DialerProxyChain { get; init; }
}

