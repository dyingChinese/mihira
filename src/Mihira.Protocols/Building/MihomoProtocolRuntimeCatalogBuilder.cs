using Mihira.Config.Models.Runtime;
using Mihira.Protocols.Abstractions;
using Mihira.Protocols.Models;

namespace Mihira.Protocols.Building;

/// <summary>
/// 将 `Config` / 运行时状态转换为 Protocols 模块可消费的运行时目录。
/// <para>
/// 当前阶段聚焦 outbound 目录、group 目录与 descriptor 桥接，不执行真实协议实例化。
/// </para>
/// </summary>
public static class MihomoProtocolRuntimeCatalogBuilder
{
    public static ProtocolRuntimeCatalog Build(MihomoConfigModel config, bool supportsDnsDialer, bool usesNatTable)
    {
        var outbounds = new Dictionary<string, OutboundProtocolNode>(StringComparer.OrdinalIgnoreCase);
        var groups = new Dictionary<string, ProtocolGroupNode>(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, definition) in config.Proxies.Definitions)
        {
            if (definition.IsProxyGroup)
            {
                continue;
            }

            outbounds[name] = BuildOutbound(definition);
        }

        foreach (var (name, group) in config.Proxies.Groups)
        {
            groups[name] = new ProtocolGroupNode
            {
                Name = name,
                Type = group.Type,
                Proxies = group.EffectiveProxies,
                Providers = group.EffectiveUseProviders,
            };
        }

        return new ProtocolRuntimeCatalog
        {
            Outbounds = outbounds,
            Groups = groups,
            SelectionPlan = new ProtocolSelectionPlan
            {
                SupportsBuiltinOutbounds = true,
                SupportsProxyGroups = groups.Count > 0,
                SupportsDialerProxyChain = outbounds.Values.Any(x => x.InstantiationPlan.RequiresDialerProxyChain),
                UsesProtocolDescriptorBridge = supportsDnsDialer || usesNatTable,
            },
            ExecutionPlan = new ProtocolExecutionPlan
            {
                SupportsConnectContextBridge = true,
                SupportsClientServerStreamPairing = true,
                SupportsForwardingPipeline = true,
                SupportsConnectResult = true,
                SupportsBidirectionalRelay = true,
            },
        };
    }

    private static OutboundProtocolNode BuildOutbound(ProxyDefinitionConfig definition)
    {
        var options = BuildFactoryOptions(definition);
        var plan = new ProtocolInstantiationPlan
        {
            CanInstantiateDirectly = !definition.IsBuiltin,
            RequiresFactory = !definition.IsBuiltin,
            RequiresDialerProxyChain = !string.IsNullOrWhiteSpace(definition.DialerProxy),
            IsTerminalBuiltin = definition.IsBuiltin,
            FactoryOptions = options,
        };

        if (definition.IsBuiltin)
        {
            return new BuiltinProtocolNode
            {
                Name = definition.Name,
                Kind = definition.Kind,
                IsBuiltin = true,
                IsProxyGroup = false,
                DialerProxy = definition.DialerProxy,
                Descriptor = new ProtocolDescriptor(definition.Kind, options),
                InstantiationPlan = plan,
                Behavior = ParseBuiltinBehavior(definition.Kind),
            };
        }

        return new RemoteEndpointProtocolNode
        {
            Name = definition.Name,
            Kind = definition.Kind,
            IsBuiltin = false,
            IsProxyGroup = false,
            DialerProxy = definition.DialerProxy,
            Descriptor = new ProtocolDescriptor(definition.Kind, options),
            InstantiationPlan = plan,
            Server = options.TryGetValue("server", out var server) ? server : null,
            Port = options.TryGetValue("port", out var portText) && int.TryParse(portText, out var port) ? port : null,
            SupportsUdp = options.TryGetValue("udp", out var udpText) && string.Equals(udpText, "true", StringComparison.OrdinalIgnoreCase),
            Family = ParseProtocolFamily(definition.Kind),
            EndpointPlan = new RemoteEndpointProtocolPlan
            {
                UsesRemoteHostPort = true,
                SupportsTcpConnect = true,
                SupportsUdpAssociate = options.TryGetValue("udp", out var udpText2) && string.Equals(udpText2, "true", StringComparison.OrdinalIgnoreCase),
                RequiresAuthentication = options.ContainsKey("username") || options.ContainsKey("password") || options.ContainsKey("uuid") || options.ContainsKey("token"),
                SupportsTlsLikeHandshake = options.ContainsKey("tls") || options.ContainsKey("servername") || options.ContainsKey("sni"),
                TransportKind = ParseTransportKind(definition.Kind, options),
                AuthenticationKind = ParseAuthenticationKind(definition.Kind, options),
                SecurityKind = ParseSecurityKind(definition.Kind, options),
            },
        };
    }

    private static ProtocolDescriptor BuildDescriptor(ProxyDefinitionConfig definition)
        => new(
            definition.Kind,
            BuildFactoryOptions(definition));

    private static IReadOnlyDictionary<string, string> BuildFactoryOptions(ProxyDefinitionConfig definition)
    {
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = definition.Name,
            ["kind"] = definition.Kind,
        };

        if (!string.IsNullOrWhiteSpace(definition.DialerProxy))
        {
            options["dialer-proxy"] = definition.DialerProxy!;
        }

        foreach (var (key, value) in definition.RawMapping)
        {
            if (value is null)
            {
                continue;
            }

            if (value is string s)
            {
                options.TryAdd(key, s);
            }
            else if (value is bool b)
            {
                options.TryAdd(key, b ? "true" : "false");
            }
            else if (value is int or long or double or float or decimal)
            {
                options.TryAdd(key, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);
            }
        }

        return options;
    }

    private static BuiltinProtocolBehavior ParseBuiltinBehavior(string kind)
        => kind.ToLowerInvariant() switch
        {
            "direct" => BuiltinProtocolBehavior.Direct,
            "reject" => BuiltinProtocolBehavior.Reject,
            "reject-drop" => BuiltinProtocolBehavior.RejectDrop,
            "pass" => BuiltinProtocolBehavior.Pass,
            "compatible" => BuiltinProtocolBehavior.Compatible,
            _ => BuiltinProtocolBehavior.Direct,
        };

    private static ProtocolFamily ParseProtocolFamily(string kind)
        => kind.ToLowerInvariant() switch
        {
            "socks5" or "socks" => ProtocolFamily.Socks,
            "http" => ProtocolFamily.Http,
            "ss" or "shadowsocks" => ProtocolFamily.Shadowsocks,
            "vmess" => ProtocolFamily.Vmess,
            "vless" => ProtocolFamily.Vless,
            "trojan" => ProtocolFamily.Trojan,
            "tuic" => ProtocolFamily.Tuic,
            _ => ProtocolFamily.Generic,
        };

    private static ProtocolTransportKind ParseTransportKind(string kind, IReadOnlyDictionary<string, string> options)
    {
        if (kind.Equals("tuic", StringComparison.OrdinalIgnoreCase))
        {
            return ProtocolTransportKind.Udp;
        }

        if (options.TryGetValue("udp", out var udp) && string.Equals(udp, "true", StringComparison.OrdinalIgnoreCase))
        {
            return ProtocolTransportKind.Mixed;
        }

        return ProtocolTransportKind.Tcp;
    }

    private static ProtocolAuthenticationKind ParseAuthenticationKind(string kind, IReadOnlyDictionary<string, string> options)
    {
        if (options.ContainsKey("username") || options.ContainsKey("password"))
        {
            return ProtocolAuthenticationKind.UserPass;
        }

        if (options.ContainsKey("token"))
        {
            return ProtocolAuthenticationKind.Token;
        }

        if (options.ContainsKey("uuid"))
        {
            return ProtocolAuthenticationKind.Uuid;
        }

        if (kind.Equals("ss", StringComparison.OrdinalIgnoreCase) || kind.Equals("shadowsocks", StringComparison.OrdinalIgnoreCase))
        {
            return ProtocolAuthenticationKind.Cipher;
        }

        return ProtocolAuthenticationKind.None;
    }

    private static ProtocolSecurityKind ParseSecurityKind(string kind, IReadOnlyDictionary<string, string> options)
    {
        if (kind.Equals("ss", StringComparison.OrdinalIgnoreCase) || kind.Equals("shadowsocks", StringComparison.OrdinalIgnoreCase))
        {
            return ProtocolSecurityKind.Cipher;
        }

        if (options.ContainsKey("tls") || options.ContainsKey("servername") || options.ContainsKey("sni"))
        {
            return ProtocolSecurityKind.TlsLike;
        }

        return ProtocolSecurityKind.None;
    }
}
