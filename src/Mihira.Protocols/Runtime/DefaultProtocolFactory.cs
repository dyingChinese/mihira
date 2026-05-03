using Mihira.Core.Logging;
using Mihira.Protocols.Abstractions;
using Mihira.Protocols.Implementations;

namespace Mihira.Protocols.Runtime;

/// <summary>
/// 最小默认协议工厂：当前支持 `direct` / `socks5` / `http`。
/// </summary>
public sealed class DefaultProtocolFactory : IProtocolFactory
{
    public ProtocolFactoryRuntimeState State { get; } = new();

    public IProxyProtocol Create(ProtocolDescriptor descriptor, IMihiraLogger logger)
    {
        try
        {
            var protocol = descriptor.Type.ToLowerInvariant() switch
            {
                "direct" => new DirectProxyProtocol(),
                "socks5" or "socks" => new Socks5ProxyProtocol(descriptor),
                "http" => new HttpConnectProxyProtocol(descriptor),
                _ => throw new InvalidOperationException($"Unsupported protocol type: {descriptor.Type}"),
            };
            State.RecordCreated(descriptor.Type, protocol.Name);
            return protocol;
        }
        catch (Exception ex)
        {
            State.RecordFailed(descriptor.Type, ex);
            throw;
        }
    }
}
