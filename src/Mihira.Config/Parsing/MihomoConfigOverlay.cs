using Mihira.Config.Models.Raw;

namespace Mihira.Config.Parsing;

/// <summary>
/// 将 YAML / JSON 规范化对象树覆盖到默认 RawConfig 上，
/// 以复现 Mihomo 的“DefaultRawConfig + Unmarshal 覆盖”行为。
/// </summary>
internal static class MihomoConfigOverlay
{
    public static void Apply(MihomoRawConfig target, Dictionary<string, object?> root)
    {
        ApplyTopLevel(target, root);
        ApplySections(target, root);
        ApplyCollections(target, root);
    }

    private static void ApplyTopLevel(MihomoRawConfig target, Dictionary<string, object?> root)
    {
        SetInt(root, "port", v => target.Port = v);
        SetInt(root, "socks-port", v => target.SocksPort = v);
        SetInt(root, "redir-port", v => target.RedirPort = v);
        SetInt(root, "tproxy-port", v => target.TProxyPort = v);
        SetInt(root, "mixed-port", v => target.MixedPort = v);
        SetString(root, "ss-config", v => target.ShadowSocksConfig = v);
        SetString(root, "vmess-config", v => target.VmessConfig = v);
        SetBool(root, "inbound-tfo", v => target.InboundTfo = v);
        SetBool(root, "inbound-mptcp", v => target.InboundMptcp = v);
        SetStringList(root, "authentication", v => target.Authentication = v);
        SetStringList(root, "skip-auth-prefixes", v => target.SkipAuthPrefixes = v);
        SetStringList(root, "lan-allowed-ips", v => target.LanAllowedIps = v);
        SetStringList(root, "lan-disallowed-ips", v => target.LanDisAllowedIps = v);
        SetBool(root, "allow-lan", v => target.AllowLan = v);
        SetString(root, "bind-address", v => target.BindAddress = v);
        SetString(root, "mode", v => target.Mode = v);
        SetBool(root, "unified-delay", v => target.UnifiedDelay = v);
        SetString(root, "log-level", v => target.LogLevel = v);
        SetBool(root, "ipv6", v => target.IPv6 = v);
        SetString(root, "external-controller", v => target.ExternalController = v);
        SetString(root, "external-controller-pipe", v => target.ExternalControllerPipe = v);
        SetString(root, "external-controller-unix", v => target.ExternalControllerUnix = v);
        SetString(root, "external-controller-tls", v => target.ExternalControllerTls = v);
        SetString(root, "external-ui", v => target.ExternalUi = v);
        SetString(root, "external-ui-url", v => target.ExternalUiUrl = v);
        SetString(root, "external-ui-name", v => target.ExternalUiName = v);
        SetString(root, "external-doh-server", v => target.ExternalDohServer = v);
        SetString(root, "secret", v => target.Secret = v);
        SetString(root, "interface-name", v => target.Interface = v);
        SetInt(root, "routing-mark", v => target.RoutingMark = v);
        SetBool(root, "geo-auto-update", v => target.GeoAutoUpdate = v);
        SetInt(root, "geo-update-interval", v => target.GeoUpdateInterval = v);
        SetBool(root, "geodata-mode", v => target.GeodataMode = v);
        SetString(root, "geodata-loader", v => target.GeodataLoader = v);
        SetString(root, "geosite-matcher", v => target.GeositeMatcher = v);
        SetBool(root, "tcp-concurrent", v => target.TcpConcurrent = v);
        SetString(root, "find-process-mode", v => target.FindProcessMode = v);
        SetString(root, "global-client-fingerprint", v => target.GlobalClientFingerprint = v);
        SetString(root, "global-ua", v => target.GlobalUa = v);
        SetBool(root, "etag-support", v => target.ETagSupport = v);
        SetInt(root, "keep-alive-idle", v => target.KeepAliveIdle = v);
        SetInt(root, "keep-alive-interval", v => target.KeepAliveInterval = v);
        SetBool(root, "disable-keep-alive", v => target.DisableKeepAlive = v);
    }

    private static void ApplySections(MihomoRawConfig target, Dictionary<string, object?> root)
    {
        if (TryGetObject(root, "external-controller-cors", out var cors))
        {
            SetStringList(cors, "allow-origins", v => target.ExternalControllerCors.AllowOrigins = v);
            SetBool(cors, "allow-private-network", v => target.ExternalControllerCors.AllowPrivateNetwork = v);
        }

        if (TryGetObject(root, "dns", out var dns))
        {
            SetBool(dns, "enable", v => target.Dns.Enable = v);
            SetBool(dns, "prefer-h3", v => target.Dns.PreferH3 = v);
            SetBool(dns, "ipv6", v => target.Dns.IPv6 = v);
            SetUInt(dns, "ipv6-timeout", v => target.Dns.IPv6Timeout = v);
            SetBool(dns, "use-hosts", v => target.Dns.UseHosts = v);
            SetBool(dns, "use-system-hosts", v => target.Dns.UseSystemHosts = v);
            SetBool(dns, "respect-rules", v => target.Dns.RespectRules = v);
            SetStringList(dns, "nameserver", v => target.Dns.NameServer = v);
            SetStringList(dns, "fallback", v => target.Dns.Fallback = v);
            SetString(dns, "listen", v => target.Dns.Listen = v);
            SetString(dns, "enhanced-mode", v => target.Dns.EnhancedMode = v);
            SetString(dns, "fake-ip-range", v => target.Dns.FakeIpRange = v);
            SetString(dns, "fake-ip-range6", v => target.Dns.FakeIpRange6 = v);
            SetStringList(dns, "fake-ip-filter", v => target.Dns.FakeIpFilter = v);
            SetString(dns, "fake-ip-filter-mode", v => target.Dns.FakeIpFilterMode = v);
            SetInt(dns, "fake-ip-ttl", v => target.Dns.FakeIpTtl = v);
            SetStringList(dns, "default-nameserver", v => target.Dns.DefaultNameserver = v);
            SetString(dns, "cache-algorithm", v => target.Dns.CacheAlgorithm = v);
            SetInt(dns, "cache-max-size", v => target.Dns.CacheMaxSize = v);
            SetObjectMap(dns, "nameserver-policy", v => target.Dns.NameServerPolicy = v);
            SetStringList(dns, "proxy-server-nameserver", v => target.Dns.ProxyServerNameserver = v);
            SetObjectMap(dns, "proxy-server-nameserver-policy", v => target.Dns.ProxyServerNameserverPolicy = v);
            SetStringList(dns, "direct-nameserver", v => target.Dns.DirectNameserver = v);
            SetBool(dns, "direct-nameserver-follow-policy", v => target.Dns.DirectNameserverFollowPolicy = v);

            if (TryGetObject(dns, "fallback-filter", out var fallbackFilter))
            {
                SetBool(fallbackFilter, "geoip", v => target.Dns.FallbackFilter.GeoIp = v);
                SetString(fallbackFilter, "geoip-code", v => target.Dns.FallbackFilter.GeoIpCode = v);
                SetStringList(fallbackFilter, "ipcidr", v => target.Dns.FallbackFilter.IpCidr = v);
                SetStringList(fallbackFilter, "domain", v => target.Dns.FallbackFilter.Domain = v);
                SetStringList(fallbackFilter, "geosite", v => target.Dns.FallbackFilter.GeoSite = v);
            }
        }

        if (TryGetObject(root, "ntp", out var ntp))
        {
            SetBool(ntp, "enable", v => target.Ntp.Enable = v);
            SetString(ntp, "server", v => target.Ntp.Server = v);
            SetInt(ntp, "port", v => target.Ntp.Port = v);
            SetInt(ntp, "interval", v => target.Ntp.Interval = v);
            SetString(ntp, "dialer-proxy", v => target.Ntp.DialerProxy = v);
            SetBool(ntp, "write-to-system", v => target.Ntp.WriteToSystem = v);
        }

        if (TryGetObject(root, "tun", out var tun))
        {
            SetBool(tun, "enable", v => target.Tun.Enable = v);
            SetString(tun, "device", v => target.Tun.Device = v);
            SetString(tun, "stack", v => target.Tun.Stack = v);
            SetStringList(tun, "dns-hijack", v => target.Tun.DnsHijack = v);
            SetBool(tun, "auto-route", v => target.Tun.AutoRoute = v);
            SetBool(tun, "auto-detect-interface", v => target.Tun.AutoDetectInterface = v);
            SetStringList(tun, "inet6-address", v => target.Tun.Inet6Address = v);
            SetBool(tun, "recvmsgx", v => target.Tun.RecvMsgX = v);
            SetBool(tun, "sendmsgx", v => target.Tun.SendMsgX = v);
        }

        if (TryGetObject(root, "tuic-server", out var tuic))
        {
            SetBool(tuic, "enable", v => target.TuicServer.Enable = v);
            SetString(tuic, "listen", v => target.TuicServer.Listen = v);
            SetStringList(tuic, "token", v => target.TuicServer.Token = v);
            SetStringDictionary(tuic, "users", v => target.TuicServer.Users = v);
            SetString(tuic, "certificate", v => target.TuicServer.Certificate = v);
            SetString(tuic, "private-key", v => target.TuicServer.PrivateKey = v);
            SetString(tuic, "congestion-controller", v => target.TuicServer.CongestionController = v);
            SetInt(tuic, "max-idle-time", v => target.TuicServer.MaxIdleTime = v);
            SetInt(tuic, "authentication-timeout", v => target.TuicServer.AuthenticationTimeout = v);
            SetStringList(tuic, "alpn", v => target.TuicServer.Alpn = v);
            SetInt(tuic, "max-udp-relay-packet-size", v => target.TuicServer.MaxUdpRelayPacketSize = v);
            SetInt(tuic, "cwnd", v => target.TuicServer.Cwnd = v);
        }

        if (TryGetObject(root, "iptables", out var iptables))
        {
            SetBool(iptables, "enable", v => target.IpTables.Enable = v);
            SetString(iptables, "inbound-interface", v => target.IpTables.InboundInterface = v);
            SetStringList(iptables, "bypass", v => target.IpTables.Bypass = v);
            SetBool(iptables, "dns-redirect", v => target.IpTables.DnsRedirect = v);
        }

        if (TryGetObject(root, "experimental", out var experimental))
        {
            SetBool(experimental, "quic-go-disable-gso", v => target.Experimental.QuicGoDisableGso = v);
            SetBool(experimental, "quic-go-disable-ecn", v => target.Experimental.QuicGoDisableEcn = v);
            SetBool(experimental, "dialer-ip4p-convert", v => target.Experimental.Ip4PEnable = v);
        }

        if (TryGetObject(root, "profile", out var profile))
        {
            SetBool(profile, "store-selected", v => target.Profile.StoreSelected = v);
            SetBool(profile, "store-fake-ip", v => target.Profile.StoreFakeIp = v);
        }

        if (TryGetObject(root, "geox-url", out var geox))
        {
            SetString(geox, "geoip", v => target.GeoXUrl.GeoIp = v);
            SetString(geox, "mmdb", v => target.GeoXUrl.Mmdb = v);
            SetString(geox, "asn", v => target.GeoXUrl.Asn = v);
            SetString(geox, "geosite", v => target.GeoXUrl.GeoSite = v);
        }

        if (TryGetObject(root, "sniffer", out var sniffer))
        {
            SetBool(sniffer, "enable", v => target.Sniffer.Enable = v);
            SetBool(sniffer, "override-destination", v => target.Sniffer.OverrideDestination = v);
            SetStringList(sniffer, "sniffing", v => target.Sniffer.Sniffing = v);
            SetStringList(sniffer, "force-domain", v => target.Sniffer.ForceDomain = v);
            SetStringList(sniffer, "skip-src-address", v => target.Sniffer.SkipSrcAddress = v);
            SetStringList(sniffer, "skip-dst-address", v => target.Sniffer.SkipDstAddress = v);
            SetStringList(sniffer, "skip-domain", v => target.Sniffer.SkipDomain = v);
            SetStringList(sniffer, "port-whitelist", v => target.Sniffer.PortWhitelist = v);
            SetBool(sniffer, "force-dns-mapping", v => target.Sniffer.ForceDnsMapping = v);
            SetBool(sniffer, "parse-pure-ip", v => target.Sniffer.ParsePureIp = v);

            if (TryGetObject(sniffer, "sniff", out var sniffMap))
            {
                target.Sniffer.Sniff = sniffMap.ToDictionary(
                    pair => pair.Key,
                    pair => ToSniffingSection(pair.Value),
                    StringComparer.OrdinalIgnoreCase);
            }
        }

        if (TryGetObject(root, "tls", out var tls))
        {
            SetString(tls, "certificate", v => target.Tls.Certificate = v);
            SetString(tls, "private-key", v => target.Tls.PrivateKey = v);
            SetString(tls, "client-auth-type", v => target.Tls.ClientAuthType = v);
            SetString(tls, "client-auth-cert", v => target.Tls.ClientAuthCert = v);
            SetString(tls, "ech-key", v => target.Tls.EchKey = v);
            SetStringList(tls, "custom-certifactes", v => target.Tls.CustomTrustCertificates = v);
            SetStringList(tls, "custom-certificates", v => target.Tls.CustomTrustCertificates = v);
        }
    }

    private static void ApplyCollections(MihomoRawConfig target, Dictionary<string, object?> root)
    {
        SetObjectMapMap(root, "proxy-providers", v => target.ProxyProviders = v);
        SetObjectMapMap(root, "rule-providers", v => target.RuleProviders = v);
        SetObjectList(root, "proxies", v => target.Proxies = v);
        SetObjectList(root, "proxy-groups", v => target.ProxyGroups = v);
        SetStringList(root, "rules", v => target.Rules = v);
        SetStringListMap(root, "sub-rules", v => target.SubRules = v);
        SetObjectList(root, "listeners", v => target.Listeners = v);
        SetObjectMap(root, "hosts", v => target.Hosts = v);
        SetObjectList(root, "tunnels", v => target.Tunnels = v);
    }

    private static RawSniffingSectionConfig ToSniffingSection(object? value)
    {
        var section = new RawSniffingSectionConfig();
        if (value is not Dictionary<string, object?> map)
        {
            return section;
        }

        SetStringList(map, "ports", v => section.Ports = v);
        SetNullableBool(map, "override-destination", v => section.OverrideDestination = v);
        return section;
    }

    private static bool TryGetObject(Dictionary<string, object?> map, string key, out Dictionary<string, object?> child)
    {
        if (map.TryGetValue(key, out var value) && value is Dictionary<string, object?> obj)
        {
            child = obj;
            return true;
        }

        child = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        return false;
    }

    private static void SetString(Dictionary<string, object?> map, string key, Action<string> setter)
    {
        if (map.TryGetValue(key, out var value) && TryConvertToString(value, out var s))
        {
            setter(s);
        }
    }

    private static void SetBool(Dictionary<string, object?> map, string key, Action<bool> setter)
    {
        if (map.TryGetValue(key, out var value) && TryConvertToBoolean(value, out var b))
        {
            setter(b);
        }
    }

    private static void SetNullableBool(Dictionary<string, object?> map, string key, Action<bool?> setter)
    {
        if (map.TryGetValue(key, out var value) && TryConvertToBoolean(value, out var b))
        {
            setter(b);
        }
    }

    private static void SetInt(Dictionary<string, object?> map, string key, Action<int> setter)
    {
        if (map.TryGetValue(key, out var value) && TryConvertToInt(value, out var i))
        {
            setter(i);
        }
    }

    private static void SetUInt(Dictionary<string, object?> map, string key, Action<uint> setter)
    {
        if (map.TryGetValue(key, out var value) && TryConvertToUInt(value, out var i))
        {
            setter(i);
        }
    }

    private static void SetStringList(Dictionary<string, object?> map, string key, Action<List<string>> setter)
    {
        if (map.TryGetValue(key, out var value))
        {
            setter(ToStringList(value));
        }
    }

    private static void SetStringDictionary(Dictionary<string, object?> map, string key, Action<Dictionary<string, string>> setter)
    {
        if (map.TryGetValue(key, out var value) && value is Dictionary<string, object?> obj)
        {
            setter(obj.ToDictionary(
                pair => pair.Key,
                pair => Convert.ToString(pair.Value) ?? string.Empty,
                StringComparer.OrdinalIgnoreCase));
        }
    }

    private static void SetObjectMap(Dictionary<string, object?> map, string key, Action<Dictionary<string, object?>> setter)
    {
        if (map.TryGetValue(key, out var value) && value is Dictionary<string, object?> obj)
        {
            setter(obj);
        }
    }

    private static void SetObjectMapMap(Dictionary<string, object?> map, string key, Action<Dictionary<string, Dictionary<string, object?>>> setter)
    {
        if (map.TryGetValue(key, out var value) && value is Dictionary<string, object?> obj)
        {
            setter(obj.ToDictionary(
                pair => pair.Key,
                pair => pair.Value as Dictionary<string, object?> ?? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
                StringComparer.OrdinalIgnoreCase));
        }
    }

    private static void SetObjectList(Dictionary<string, object?> map, string key, Action<List<Dictionary<string, object?>>> setter)
    {
        if (map.TryGetValue(key, out var value) && value is IEnumerable<object> list)
        {
            setter(list
                .Select(item => item as Dictionary<string, object?> ?? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase))
                .ToList());
        }
    }

    private static void SetStringListMap(Dictionary<string, object?> map, string key, Action<Dictionary<string, List<string>>> setter)
    {
        if (map.TryGetValue(key, out var value) && value is Dictionary<string, object?> obj)
        {
            setter(obj.ToDictionary(
                pair => pair.Key,
                pair => ToStringList(pair.Value),
                StringComparer.OrdinalIgnoreCase));
        }
    }

    private static List<string> ToStringList(object? value)
    {
        return value switch
        {
            null => [],
            List<object?> list => list
                .Where(item => item is not null)
                .Select(item => Convert.ToString(item) ?? string.Empty)
                .ToList(),
            IEnumerable<object> list => list
                .Select(item => Convert.ToString(item) ?? string.Empty)
                .ToList(),
            _ => [Convert.ToString(value) ?? string.Empty],
        };
    }

    private static bool TryConvertToString(object? value, out string result)
    {
        if (value is null)
        {
            result = string.Empty;
            return false;
        }

        result = Convert.ToString(value) ?? string.Empty;
        return true;
    }

    private static bool TryConvertToBoolean(object? value, out bool result)
    {
        switch (value)
        {
            case bool b:
                result = b;
                return true;
            case string s when bool.TryParse(s, out var parsed):
                result = parsed;
                return true;
            case long l:
                result = l != 0;
                return true;
            case int i:
                result = i != 0;
                return true;
            case double d:
                result = Math.Abs(d) > double.Epsilon;
                return true;
            default:
                result = false;
                return false;
        }
    }

    private static bool TryConvertToInt(object? value, out int result)
    {
        switch (value)
        {
            case int i:
                result = i;
                return true;
            case long l when l is >= int.MinValue and <= int.MaxValue:
                result = (int)l;
                return true;
            case double d when d is >= int.MinValue and <= int.MaxValue:
                result = (int)d;
                return true;
            case string s when int.TryParse(s, out var parsed):
                result = parsed;
                return true;
            default:
                result = 0;
                return false;
        }
    }

    private static bool TryConvertToUInt(object? value, out uint result)
    {
        switch (value)
        {
            case uint i:
                result = i;
                return true;
            case long l when l >= 0:
                result = (uint)l;
                return true;
            case double d when d >= 0:
                result = (uint)d;
                return true;
            case string s when uint.TryParse(s, out var parsed):
                result = parsed;
                return true;
            default:
                result = 0;
                return false;
        }
    }
}
