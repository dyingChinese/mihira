using Mihira.Protocols.Models;

namespace Mihira.Protocols.Runtime;

/// <summary>
/// 根据 outbound 名称从 `ProtocolRuntimeCatalog` 解析选择结果。
/// </summary>
public static class ProtocolOutboundSelector
{
    public static ProtocolSelectionResult Resolve(ProtocolRuntimeCatalog catalog, string outboundName)
    {
        if (catalog.Groups.TryGetValue(outboundName, out var group))
        {
            return new ProtocolSelectionResult
            {
                Name = outboundName,
                IsBuiltin = false,
                IsGroup = true,
                Descriptor = null,
                Outbound = null,
                Group = group,
                DialerProxyChain = [],
            };
        }

        if (!catalog.Outbounds.TryGetValue(outboundName, out var outbound))
        {
            throw new InvalidOperationException($"Outbound not found: {outboundName}");
        }

        return new ProtocolSelectionResult
        {
            Name = outboundName,
            IsBuiltin = outbound.IsBuiltin,
            IsGroup = false,
            Descriptor = outbound.Descriptor,
            Outbound = outbound,
            Group = null,
            DialerProxyChain = BuildDialerChain(catalog, outbound),
        };
    }

    private static IReadOnlyList<string> BuildDialerChain(ProtocolRuntimeCatalog catalog, OutboundProtocolNode outbound)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var current = outbound.DialerProxy;

        while (!string.IsNullOrWhiteSpace(current))
        {
            if (!seen.Add(current))
            {
                throw new InvalidOperationException($"Dialer proxy loop detected: {current}");
            }

            result.Add(current);

            if (!catalog.Outbounds.TryGetValue(current, out var next))
            {
                break;
            }

            current = next.DialerProxy;
        }

        return result;
    }
}

