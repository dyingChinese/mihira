using Mihira.Core.Logging;

namespace Mihira.Protocols.Abstractions;

/// <summary>
/// 协议实例工厂（工厂模式）。
/// </summary>
public interface IProtocolFactory
{
    /// <summary>
    /// 创建协议处理器（根据配置/目标/上下文）。
    /// </summary>
    IProxyProtocol Create(ProtocolDescriptor descriptor, IMihiraLogger logger);
}

/// <summary>
/// 协议处理器抽象（每种协议：SOCKS/HTTP/SS/VLESS/... 实现）。
/// </summary>
public interface IProxyProtocol
{
    string Name { get; }

    /// <summary>
    /// 建立出站连接与握手（TAP 异步）。
    /// </summary>
    ValueTask<ProtocolConnectResult> ConnectAsync(ProtocolConnectContext context, CancellationToken cancellationToken);
}

/// <summary>
/// 协议描述符（由 Config 模块解析得到；此处保持最小抽象，后续可扩展）。
/// </summary>
public sealed record ProtocolDescriptor(string Type, IReadOnlyDictionary<string, string> Options);

/// <summary>
/// 协议连接上下文（由 Network/Host 组装）。
/// </summary>
public sealed class ProtocolConnectContext
{
    public string? TraceId { get; init; }
    public IReadOnlyDictionary<string, string>? Attributes { get; init; }
    public required string TargetHost { get; init; }
    public required int TargetPort { get; init; }
    public required Stream ClientStream { get; init; }
    public Stream? ServerStream { get; init; }
    public Func<string, int, CancellationToken, ValueTask<Stream>>? StreamConnector { get; init; }

    public ValueTask<Stream> ConnectToAsync(string host, int port, CancellationToken cancellationToken)
        => StreamConnector is not null
            ? StreamConnector(host, port, cancellationToken)
            : Runtime.TcpHelpers.ConnectTcpAsync(host, port, cancellationToken);
}

/// <summary>
/// 协议连接结果。
/// </summary>
public sealed class ProtocolConnectResult
{
    public string? TraceId { get; init; }
    public required bool Connected { get; init; }
    public required bool SupportsUdpRelay { get; init; }
    public required Stream ServerStream { get; init; }
    public bool DisposeServerStreamOnCompletion { get; init; } = true;
    public bool DisposeClientStreamOnCompletion { get; init; } = false;
    public IReadOnlyDictionary<string, string>? Attributes { get; init; }
}
