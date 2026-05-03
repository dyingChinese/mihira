using Mihira.Config.Exceptions;
using Mihira.Config.Models.Runtime;

namespace Mihira.Config.Compatibility;

/// <summary>
/// 迁移自 Mihomo `parsePureDNSServer` / `parseNameServer` 的 C# 兼容实现。
/// <para>
/// 当前聚焦 Config 前序依赖最强的 DNS 解析链路，便于后续 Network / Rules 复用。
/// </para>
/// </summary>
internal static class MihomoDnsParser
{
    public static IReadOnlyList<DnsNameServerConfig> ParseNameServers(
        IEnumerable<string> servers,
        bool respectRules,
        bool preferH3)
    {
        var results = new List<DnsNameServerConfig>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var index = 0;

        foreach (var rawServer in servers)
        {
            var server = ParsePureDnsServer(rawServer);

            if (!Uri.TryCreate(server, UriKind.Absolute, out var uri))
            {
                throw Error("CONFIG_DNS_NAMESERVER_FORMAT", $"DNS NameServer[{index}] format error: invalid uri", rawServer, index);
            }

            var fragment = uri.Fragment;
            if (fragment.StartsWith('#'))
            {
                fragment = fragment[1..];
            }

            var proxyName = string.Empty;
            var parameters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var segment in fragment.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = segment.Split('=', 2, StringSplitOptions.TrimEntries);
                if (parts.Length == 1)
                {
                    proxyName = parts[0];
                }
                else if (parts.Length == 2)
                {
                    parameters[parts[0]] = parts[1];
                }
            }

            string addr;
            string net;
            switch (uri.Scheme.ToLowerInvariant())
            {
                case "udp":
                    addr = WithDefaultPort(uri, "53");
                    net = string.Empty;
                    break;
                case "tcp":
                    addr = WithDefaultPort(uri, "53");
                    net = "tcp";
                    break;
                case "tls":
                    addr = WithDefaultPort(uri, "853");
                    net = "tls";
                    break;
                case "http":
                    addr = BuildHttpLikeUrl(uri, "80");
                    net = "https";
                    break;
                case "https":
                    addr = BuildHttpLikeUrl(uri, "443");
                    net = "https";
                    break;
                case "quic":
                    addr = WithDefaultPort(uri, "853");
                    net = "quic";
                    break;
                case "system":
                    addr = string.Empty;
                    net = "system";
                    break;
                case "dhcp":
                    addr = server["dhcp://".Length..];
                    if (string.Equals(addr, "system", StringComparison.OrdinalIgnoreCase))
                    {
                        addr = string.Empty;
                        net = "system";
                    }
                    else
                    {
                        net = "dhcp";
                    }
                    break;
                case "rcode":
                    addr = uri.Host;
                    net = "rcode";
                    ValidateRcode(addr, index, rawServer);
                    break;
                default:
                    throw Error("CONFIG_DNS_UNSUPPORTED_SCHEME", $"DNS NameServer[{index}] unsupport scheme: {uri.Scheme}", rawServer, index);
            }

            if (respectRules && string.IsNullOrWhiteSpace(proxyName))
            {
                proxyName = "respect-rules";
            }

            var nameserver = new DnsNameServerConfig
            {
                Net = net,
                Addr = addr,
                ProxyName = proxyName,
                Params = parameters,
                PreferH3 = preferH3,
            };

            if (seen.Add(nameserver.IdentityKey()))
            {
                results.Add(nameserver);
            }

            index++;
        }

        return results;
    }

    public static string ParsePureDnsServer(string server)
    {
        if (string.Equals(server, "system", StringComparison.OrdinalIgnoreCase))
        {
            return "system://";
        }

        if (Uri.TryCreate(server, UriKind.Absolute, out _))
        {
            return server;
        }

        if (server.Contains(':') && !server.Contains(']') && !server.Contains('.'))
        {
            return $"udp://[{server}]";
        }

        return $"udp://{server}";
    }

    private static string WithDefaultPort(Uri uri, string defaultPort)
    {
        var host = uri.Host;
        var port = uri.IsDefaultPort ? defaultPort : uri.Port.ToString();

        if (string.IsNullOrWhiteSpace(host))
        {
            throw new InvalidOperationException("host is empty");
        }

        return host.Contains(':', StringComparison.Ordinal) && !host.StartsWith("[", StringComparison.Ordinal)
            ? $"[{host}]:{port}"
            : $"{host}:{port}";
    }

    private static string BuildHttpLikeUrl(Uri uri, string defaultPort)
    {
        var authority = WithDefaultPort(uri, defaultPort);
        var userInfo = string.IsNullOrEmpty(uri.UserInfo) ? string.Empty : $"{uri.UserInfo}@";
        var path = string.IsNullOrEmpty(uri.AbsolutePath) ? "/" : uri.AbsolutePath;
        var query = string.IsNullOrEmpty(uri.Query) ? string.Empty : uri.Query;
        return $"{uri.Scheme}://{userInfo}{authority}{path}{query}";
    }

    private static void ValidateRcode(string addr, int index, string rawServer)
    {
        var supported = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "success",
            "format_error",
            "server_failure",
            "name_error",
            "not_implemented",
            "refused",
        };

        if (!supported.Contains(addr))
        {
            throw Error("CONFIG_DNS_RCODE_UNSUPPORTED", $"DNS NameServer[{index}] format error: unsupported RCode type: {addr}", rawServer, index);
        }
    }

    private static MihiraConfigException Error(string code, string message, string rawServer, int index)
        => new(
            code,
            message,
            new Dictionary<string, object?>
            {
                ["nameserver-index"] = index,
                ["nameserver-raw"] = rawServer,
            });
}
