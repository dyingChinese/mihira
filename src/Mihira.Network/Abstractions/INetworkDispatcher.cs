using Mihira.Protocols.Abstractions;

namespace Mihira.Network.Abstractions;

/// <summary>
/// 网络调度器：负责路由决策、协议选择、连接建立与转发（策略模式 + TAP）。
/// </summary>
public interface INetworkDispatcher
{
    ValueTask DispatchAsync(DispatchRequest request, CancellationToken cancellationToken);
}

public sealed class DispatchRequest
{
    public string? TraceId { get; init; }
    public IReadOnlyDictionary<string, string>? Attributes { get; init; }
    public required string SourceTag { get; init; }
    public required string DestinationHost { get; init; }
    public required int DestinationPort { get; init; }
    public required Stream ClientStream { get; init; }

    /// <summary>
    /// 由规则模块选出的 outbound 名称。
    /// </summary>
    public string? SelectedOutboundName { get; init; }

    /// <summary>
    /// 由规则模块选出的协议/出站信息。
    /// </summary>
    public ProtocolDescriptor? SelectedProtocol { get; init; }
}
