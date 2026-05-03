using Mihira.Protocols.Abstractions;

namespace Mihira.Protocols.Models;

/// <summary>
/// Protocols 模块运行时目录。
/// </summary>
public sealed class ProtocolRuntimeCatalog
{
    public required IReadOnlyDictionary<string, OutboundProtocolNode> Outbounds { get; init; }
    public required IReadOnlyDictionary<string, ProtocolGroupNode> Groups { get; init; }
    public required ProtocolSelectionPlan SelectionPlan { get; init; }
    public required ProtocolExecutionPlan ExecutionPlan { get; init; }
}

public sealed class OutboundProtocolNode
{
    public required string Name { get; init; }
    public required string Kind { get; init; }
    public required bool IsBuiltin { get; init; }
    public required bool IsProxyGroup { get; init; }
    public required string? DialerProxy { get; init; }
    public required ProtocolDescriptor Descriptor { get; init; }
    public required ProtocolInstantiationPlan InstantiationPlan { get; init; }
}

public sealed class BuiltinProtocolNode : OutboundProtocolNode
{
    public required BuiltinProtocolBehavior Behavior { get; init; }
}

public sealed class RemoteEndpointProtocolNode : OutboundProtocolNode
{
    public required string? Server { get; init; }
    public required int? Port { get; init; }
    public required bool SupportsUdp { get; init; }
    public required ProtocolFamily Family { get; init; }
    public required RemoteEndpointProtocolPlan EndpointPlan { get; init; }
}

public sealed class ProtocolGroupNode
{
    public required string Name { get; init; }
    public required string Type { get; init; }
    public required IReadOnlyList<string> Proxies { get; init; }
    public required IReadOnlyList<string> Providers { get; init; }
}

public sealed class ProtocolSelectionPlan
{
    public required bool SupportsBuiltinOutbounds { get; init; }
    public required bool SupportsProxyGroups { get; init; }
    public required bool SupportsDialerProxyChain { get; init; }
    public required bool UsesProtocolDescriptorBridge { get; init; }
}

public sealed class ProtocolInstantiationPlan
{
    public required bool CanInstantiateDirectly { get; init; }
    public required bool RequiresFactory { get; init; }
    public required bool RequiresDialerProxyChain { get; init; }
    public required bool IsTerminalBuiltin { get; init; }
    public required IReadOnlyDictionary<string, string> FactoryOptions { get; init; }
}

public sealed class ProtocolExecutionPlan
{
    public required bool SupportsConnectContextBridge { get; init; }
    public required bool SupportsClientServerStreamPairing { get; init; }
    public required bool SupportsForwardingPipeline { get; init; }
    public required bool SupportsConnectResult { get; init; }
    public required bool SupportsBidirectionalRelay { get; init; }
}

public enum BuiltinProtocolBehavior
{
    Direct,
    Reject,
    RejectDrop,
    Pass,
    Compatible,
}

public sealed class RemoteEndpointProtocolPlan
{
    public required bool UsesRemoteHostPort { get; init; }
    public required bool SupportsTcpConnect { get; init; }
    public required bool SupportsUdpAssociate { get; init; }
    public required bool RequiresAuthentication { get; init; }
    public required bool SupportsTlsLikeHandshake { get; init; }
    public required ProtocolTransportKind TransportKind { get; init; }
    public required ProtocolAuthenticationKind AuthenticationKind { get; init; }
    public required ProtocolSecurityKind SecurityKind { get; init; }
}

public enum ProtocolFamily
{
    Socks,
    Http,
    Shadowsocks,
    Vmess,
    Vless,
    Trojan,
    Tuic,
    Generic,
}

public enum ProtocolTransportKind
{
    Tcp,
    Udp,
    Mixed,
}

public enum ProtocolAuthenticationKind
{
    None,
    UserPass,
    Token,
    Uuid,
    Cipher,
}

public enum ProtocolSecurityKind
{
    None,
    TlsLike,
    Cipher,
}
