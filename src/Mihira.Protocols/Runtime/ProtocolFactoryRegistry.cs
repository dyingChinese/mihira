using Mihira.Core.Logging;
using Mihira.Protocols.Abstractions;

namespace Mihira.Protocols.Runtime;

/// <summary>
/// 协议工厂注册表。
/// </summary>
public sealed class ProtocolFactoryRegistry
{
    private readonly Dictionary<string, IProtocolFactory> _factories = new(StringComparer.OrdinalIgnoreCase);

    public void Register(string protocolType, IProtocolFactory factory)
    {
        _factories[protocolType] = factory;
    }

    public bool CanCreate(string protocolType) => _factories.ContainsKey(protocolType);

    public IProxyProtocol Create(ProtocolDescriptor descriptor, IMihiraLogger logger)
    {
        if (!_factories.TryGetValue(descriptor.Type, out var factory))
        {
            throw new InvalidOperationException($"Protocol factory not found: {descriptor.Type}");
        }

        return factory.Create(descriptor, logger);
    }
}

