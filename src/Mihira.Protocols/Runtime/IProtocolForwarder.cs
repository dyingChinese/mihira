using Mihira.Protocols.Abstractions;

namespace Mihira.Protocols.Runtime;

/// <summary>
/// 协议转发器抽象。
/// <para>
/// 负责在协议连接建立后接管 client/server stream 的双向转发。
/// </para>
/// </summary>
public interface IProtocolForwarder
{
    ValueTask ForwardAsync(ProtocolForwardContext context, CancellationToken cancellationToken);
}

public sealed class ProtocolForwardContext
{
    public string? TraceId { get; init; }
    public IReadOnlyDictionary<string, string>? Attributes { get; init; }
    public required ProtocolConnectContext ConnectContext { get; init; }
    public required ProtocolConnectResult ConnectResult { get; init; }
}
