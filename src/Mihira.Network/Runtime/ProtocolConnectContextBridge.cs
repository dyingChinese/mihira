using Mihira.Network.Abstractions;
using Mihira.Protocols.Abstractions;

namespace Mihira.Network.Runtime;

/// <summary>
/// 将 `Network.DispatchRequest` 桥接为 `ProtocolConnectContext`。
/// <para>
/// 当前阶段只完成上下文装配，不负责真实远端连接创建。
/// </para>
/// </summary>
public static class ProtocolConnectContextBridge
{
    public static ProtocolConnectContext Create(
        DispatchRequest request,
        Stream? serverStream = null,
        Func<string, int, CancellationToken, ValueTask<Stream>>? streamConnector = null)
    {
        return new ProtocolConnectContext
        {
            TraceId = request.TraceId,
            Attributes = request.Attributes,
            TargetHost = request.DestinationHost,
            TargetPort = request.DestinationPort,
            ClientStream = request.ClientStream,
            ServerStream = serverStream,
            StreamConnector = streamConnector,
        };
    }
}
