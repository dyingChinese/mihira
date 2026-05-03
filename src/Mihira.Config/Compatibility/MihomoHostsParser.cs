using Mihira.Config.Exceptions;
using Mihira.Config.Models.Runtime;
using System.Net;

namespace Mihira.Config.Compatibility;

/// <summary>
/// 迁移自 Mihomo `parseHosts` 的 C# 兼容实现。
/// </summary>
internal static class MihomoHostsParser
{
    public static HostMappingsConfig Parse(IReadOnlyDictionary<string, object?> rawHosts)
    {
        var entries = new Dictionary<string, HostMappingEntry>(StringComparer.OrdinalIgnoreCase)
        {
            ["localhost"] = new()
            {
                Domain = "localhost",
                IsDomainAlias = false,
                AliasTarget = null,
                IpAddresses = ["127.0.0.1"],
            },
        };

        foreach (var pair in rawHosts)
        {
            var domain = pair.Key;
            var hosts = ToStringList(pair.Value);
            if (hosts.Count == 1 && string.Equals(hosts[0], "lan", StringComparison.OrdinalIgnoreCase))
            {
                hosts = ResolveLanAddresses();
            }

            var entry = BuildEntry(domain, hosts);
            if (entry.IsDomainAlias)
            {
                ValidateAliasCycle(domain, entry.AliasTarget!, entries);
            }

            entries[domain] = entry;
        }

        return new HostMappingsConfig { Entries = entries };
    }

    private static HostMappingEntry BuildEntry(string domain, IReadOnlyList<string> hosts)
    {
        if (hosts.Count == 0)
        {
            throw new MihiraConfigException(
                "CONFIG_HOST_INVALID",
                $"{domain} is not a valid value",
                new Dictionary<string, object?> { ["domain"] = domain });
        }

        if (hosts.Count == 1 && Uri.CheckHostName(hosts[0]) is UriHostNameType.Dns)
        {
            return new HostMappingEntry
            {
                Domain = domain,
                IsDomainAlias = true,
                AliasTarget = hosts[0],
                IpAddresses = [],
            };
        }

        var ips = new List<string>();
        foreach (var host in hosts)
        {
            if (IPAddress.TryParse(host, out _))
            {
                ips.Add(host);
                continue;
            }

            throw new MihiraConfigException(
                "CONFIG_HOST_INVALID",
                $"{string.Join(", ", hosts)} is not a valid value",
                new Dictionary<string, object?> { ["domain"] = domain, ["host"] = host });
        }

        return new HostMappingEntry
        {
            Domain = domain,
            IsDomainAlias = false,
            AliasTarget = null,
            IpAddresses = ips,
        };
    }

    private static void ValidateAliasCycle(
        string domain,
        string aliasTarget,
        IReadOnlyDictionary<string, HostMappingEntry> existingEntries)
    {
        var next = aliasTarget;
        while (existingEntries.TryGetValue(next, out var found) && found.IsDomainAlias && !string.IsNullOrWhiteSpace(found.AliasTarget))
        {
            if (string.Equals(found.AliasTarget, domain, StringComparison.OrdinalIgnoreCase))
            {
                throw new MihiraConfigException(
                    "CONFIG_HOST_CYCLE",
                    $"{domain}, there is a cycle in domain name mapping",
                    new Dictionary<string, object?> { ["domain"] = domain, ["alias-target"] = aliasTarget });
            }

            next = found.AliasTarget;
        }
    }

    private static List<string> ResolveLanAddresses()
    {
        var results = new List<string>();
        try
        {
            foreach (var address in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
            {
                if (IPAddress.IsLoopback(address) || address.IsIPv6LinkLocal)
                {
                    continue;
                }

                results.Add(address.ToString());
            }
        }
        catch
        {
            // 对齐 Mihomo：解析 LAN 失败时记录并继续；当前静态阶段不抛错，中断成本过高。
        }

        return results;
    }

    private static List<string> ToStringList(object? value)
    {
        return value switch
        {
            null => [],
            string s => [s],
            IEnumerable<string> arr => arr.ToList(),
            IEnumerable<object> arr => arr.Select(x => Convert.ToString(x) ?? string.Empty).ToList(),
            _ => [Convert.ToString(value) ?? string.Empty],
        };
    }
}

