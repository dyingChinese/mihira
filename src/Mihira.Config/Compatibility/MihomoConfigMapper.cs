using Mihira.Config.Exceptions;
using Mihira.Config.Models.Raw;
using Mihira.Config.Models.Runtime;

namespace Mihira.Config.Compatibility;

/// <summary>
/// 将 RawConfig 映射为运行时 ConfigModel。
/// <para>
/// 对齐 Mihomo `ParseRawConfig` 的阶段化思路，但当前仅完成 Config 前序依赖必要部分：
/// General / Controller / Experimental / IPTables / NTP / Profile / TLS / DNS / Sniffer / Users / Hosts / Proxies。
/// </para>
/// </summary>
internal static class MihomoConfigMapper
{
    public static MihomoConfigModel Map(MihomoRawConfig raw)
    {
        var adjustedRaw = Clone(raw);
        ApplyIpv6Adjustment(adjustedRaw);

        var controller = ParseController(adjustedRaw);
        var experimental = ParseExperimental(adjustedRaw);
        var iptables = ParseIpTables(adjustedRaw);
        var ntp = ParseNtp(adjustedRaw);
        var profile = ParseProfile(adjustedRaw);
        var tls = ParseTls(adjustedRaw);
        var dns = ParseDns(adjustedRaw);
        var tun = ParseTun(adjustedRaw, dns);
        var tuic = ParseTuicServer(adjustedRaw);
        var general = ParseGeneral(adjustedRaw, tun, tuic);
        var sniffer = ParseSniffer(adjustedRaw);
        var hosts = MihomoHostsParser.Parse(adjustedRaw.Hosts);
        var proxies = MihomoProxyCatalogParser.Parse(adjustedRaw);
        var rules = MihomoRuleCatalogParser.Parse(adjustedRaw, proxies);
        var listeners = MihomoListenerCatalogParser.Parse(adjustedRaw);

        return new MihomoConfigModel
        {
            General = general,
            Controller = controller,
            Experimental = experimental,
            IpTables = iptables,
            Ntp = ntp,
            Dns = dns,
            Profile = profile,
            Tls = tls,
            Sniffer = sniffer,
            Users = ParseUsers(adjustedRaw.Authentication),
            Hosts = hosts,
            Proxies = proxies,
            Rules = rules,
            Listeners = listeners,
            Deferred = new DeferredConfigCollections
            {
                Hosts = new Dictionary<string, object?>(adjustedRaw.Hosts, StringComparer.OrdinalIgnoreCase),
                Tunnels = adjustedRaw.Tunnels.Select(CloneDictionary).ToList(),
                ProxyProviders = adjustedRaw.ProxyProviders.ToDictionary(x => x.Key, x => CloneDictionary(x.Value), StringComparer.OrdinalIgnoreCase),
                RuleProviders = adjustedRaw.RuleProviders.ToDictionary(x => x.Key, x => CloneDictionary(x.Value), StringComparer.OrdinalIgnoreCase),
                Proxies = adjustedRaw.Proxies.Select(CloneDictionary).ToList(),
                ProxyGroups = adjustedRaw.ProxyGroups.Select(CloneDictionary).ToList(),
                Rules = adjustedRaw.Rules.ToList(),
                SubRules = adjustedRaw.SubRules.ToDictionary(x => x.Key, x => x.Value.ToList(), StringComparer.OrdinalIgnoreCase),
                Listeners = adjustedRaw.Listeners.Select(CloneDictionary).ToList(),
            },
            DeferredPlan = CreateDeferredPlan(adjustedRaw),
        };
    }

    private static DeferredConfigPlan CreateDeferredPlan(MihomoRawConfig raw)
    {
        return new DeferredConfigPlan
        {
            Entries = new DeferredConfigEntryPlan[]
            {
                CreateDeferredEntry("hosts", raw.Hosts.Count, DeferredConfigRebuildStage.ConfigOnly),
                CreateDeferredEntry("tunnels", raw.Tunnels.Count, DeferredConfigRebuildStage.Network),
                CreateDeferredEntry("proxy-providers", raw.ProxyProviders.Count, DeferredConfigRebuildStage.Protocols),
                CreateDeferredEntry("rule-providers", raw.RuleProviders.Count, DeferredConfigRebuildStage.Rules),
                CreateDeferredEntry("proxies", raw.Proxies.Count, DeferredConfigRebuildStage.Protocols),
                CreateDeferredEntry("proxy-groups", raw.ProxyGroups.Count, DeferredConfigRebuildStage.Protocols),
                CreateDeferredEntry("rules", raw.Rules.Count, DeferredConfigRebuildStage.Rules),
                CreateDeferredEntry("sub-rules", raw.SubRules.Count, DeferredConfigRebuildStage.Rules),
                CreateDeferredEntry("listeners", raw.Listeners.Count, DeferredConfigRebuildStage.Network),
            },
        };
    }

    private static DeferredConfigEntryPlan CreateDeferredEntry(
        string name,
        int entryCount,
        DeferredConfigRebuildStage rebuildStage)
        => new()
        {
            Name = name,
            EntryCount = entryCount,
            HasEntries = entryCount > 0,
            RebuildStage = rebuildStage,
        };

    private static GeneralConfig ParseGeneral(
        MihomoRawConfig raw,
        TunRuntimeConfig tun,
        TuicServerRuntimeConfig tuicServer)
        => new()
        {
            Inbound = new InboundConfig
            {
                Port = raw.Port,
                SocksPort = raw.SocksPort,
                RedirPort = raw.RedirPort,
                TProxyPort = raw.TProxyPort,
                MixedPort = raw.MixedPort,
                ShadowSocksConfig = raw.ShadowSocksConfig,
                VmessConfig = raw.VmessConfig,
                Authentication = raw.Authentication.ToList(),
                SkipAuthPrefixes = raw.SkipAuthPrefixes.ToList(),
                LanAllowedIps = raw.LanAllowedIps.ToList(),
                LanDisAllowedIps = raw.LanDisAllowedIps.ToList(),
                AllowLan = raw.AllowLan,
                BindAddress = raw.BindAddress,
                InboundTfo = raw.InboundTfo,
                InboundMptcp = raw.InboundMptcp,
            },
            Mode = raw.Mode,
            UnifiedDelay = raw.UnifiedDelay,
            LogLevel = raw.LogLevel,
            IPv6 = raw.IPv6,
            InterfaceName = raw.Interface,
            RoutingMark = raw.RoutingMark,
            GeoXUrl = new GeoXUrlConfig
            {
                GeoIp = raw.GeoXUrl.GeoIp,
                Mmdb = raw.GeoXUrl.Mmdb,
                Asn = raw.GeoXUrl.Asn,
                GeoSite = raw.GeoXUrl.GeoSite,
            },
            GeoAutoUpdate = raw.GeoAutoUpdate,
            GeoUpdateInterval = raw.GeoUpdateInterval,
            GeodataMode = raw.GeodataMode,
            GeodataLoader = raw.GeodataLoader,
            GeositeMatcher = raw.GeositeMatcher,
            TcpConcurrent = raw.TcpConcurrent,
            FindProcessMode = raw.FindProcessMode,
            GlobalClientFingerprint = raw.GlobalClientFingerprint,
            GlobalUa = raw.GlobalUa,
            ETagSupport = raw.ETagSupport,
            KeepAliveIdle = raw.KeepAliveIdle,
            KeepAliveInterval = raw.KeepAliveInterval,
            DisableKeepAlive = raw.DisableKeepAlive,
            Tun = tun,
            TuicServer = tuicServer,
        };

    private static ControllerConfig ParseController(MihomoRawConfig raw)
    {
        if (Path.IsPathRooted(raw.ExternalUiName))
        {
            throw new MihiraConfigException(
                "CONFIG_CONTROLLER_UI_NAME_NOT_LOCAL",
                $"external UI name is not local: {raw.ExternalUiName}",
                new Dictionary<string, object?> { ["external-ui-name"] = raw.ExternalUiName });
        }

        return new ControllerConfig
        {
            ExternalController = raw.ExternalController,
            ExternalControllerTls = raw.ExternalControllerTls,
            ExternalControllerUnix = raw.ExternalControllerUnix,
            ExternalControllerPipe = raw.ExternalControllerPipe,
            ExternalUi = raw.ExternalUi,
            ExternalUiUrl = raw.ExternalUiUrl,
            ExternalUiName = raw.ExternalUiName,
            ExternalDohServer = raw.ExternalDohServer,
            Secret = raw.Secret,
            Cors = new CorsConfig
            {
                AllowOrigins = raw.ExternalControllerCors.AllowOrigins.ToList(),
                AllowPrivateNetwork = raw.ExternalControllerCors.AllowPrivateNetwork,
            },
        };
    }

    private static ExperimentalConfig ParseExperimental(MihomoRawConfig raw)
        => new()
        {
            QuicGoDisableGso = raw.Experimental.QuicGoDisableGso,
            QuicGoDisableEcn = raw.Experimental.QuicGoDisableEcn,
            Ip4PEnable = raw.Experimental.Ip4PEnable,
        };

    private static IpTablesConfig ParseIpTables(MihomoRawConfig raw)
        => new()
        {
            Enable = raw.IpTables.Enable,
            InboundInterface = raw.IpTables.InboundInterface,
            Bypass = raw.IpTables.Bypass.ToList(),
            DnsRedirect = raw.IpTables.DnsRedirect,
        };

    private static NtpConfig ParseNtp(MihomoRawConfig raw)
        => new()
        {
            Enable = raw.Ntp.Enable,
            Server = raw.Ntp.Server,
            Port = raw.Ntp.Port,
            Interval = raw.Ntp.Interval,
            DialerProxy = raw.Ntp.DialerProxy,
            WriteToSystem = raw.Ntp.WriteToSystem,
        };

    private static ProfileConfig ParseProfile(MihomoRawConfig raw)
        => new()
        {
            StoreSelected = raw.Profile.StoreSelected,
            StoreFakeIp = raw.Profile.StoreFakeIp,
        };

    private static TlsConfig ParseTls(MihomoRawConfig raw)
        => new()
        {
            Certificate = raw.Tls.Certificate,
            PrivateKey = raw.Tls.PrivateKey,
            ClientAuthType = raw.Tls.ClientAuthType,
            ClientAuthCert = raw.Tls.ClientAuthCert,
            EchKey = raw.Tls.EchKey,
            CustomTrustCertificates = raw.Tls.CustomTrustCertificates.ToList(),
        };

    private static DnsConfig ParseDns(MihomoRawConfig raw)
    {
        var dns = raw.Dns;
        if (dns.Enable && dns.NameServer.Count == 0)
        {
            throw new MihiraConfigException("CONFIG_DNS_EMPTY_NAMESERVER", "if DNS configuration is turned on, NameServer cannot be empty");
        }

        if (dns.RespectRules && dns.ProxyServerNameserver.Count == 0)
        {
            throw new MihiraConfigException("CONFIG_DNS_PROXY_NAMESERVER_REQUIRED", "if “respect-rules” is turned on, “proxy-server-nameserver” cannot be empty");
        }

        if (dns.DefaultNameserver.Count == 0)
        {
            throw new MihiraConfigException("CONFIG_DNS_DEFAULT_NAMESERVER_EMPTY", "default nameserver should have at least one nameserver");
        }

        var nameServers = MihomoDnsParser.ParseNameServers(dns.NameServer, dns.RespectRules, dns.PreferH3);
        var fallbackNameServers = MihomoDnsParser.ParseNameServers(dns.Fallback, dns.RespectRules, dns.PreferH3);
        var proxyServerNameservers = MihomoDnsParser.ParseNameServers(dns.ProxyServerNameserver, false, dns.PreferH3);
        var directNameServers = MihomoDnsParser.ParseNameServers(dns.DirectNameserver, false, dns.PreferH3);
        var defaultNameServers = MihomoDnsParser.ParseNameServers(dns.DefaultNameserver, false, dns.PreferH3);
        ValidateDefaultNameserversArePureIp(defaultNameServers);

        var nameServerPolicies = ParseNameServerPolicies(dns.NameServerPolicy, dns.RespectRules, dns.PreferH3);
        var proxyServerPolicies = ParseNameServerPolicies(dns.ProxyServerNameserverPolicy, false, dns.PreferH3);
        var fakeIpFilterMatchers = ParseDnsMatchers(dns.FakeIpFilter, "dns.fake-ip-filter");
        var fallbackDomainMatchers = ParseDnsMatchers(dns.FallbackFilter.Domain, "dns.fallback-filter.domain");
        var fallbackIpCidrPlans = ParseDnsIpCidrs(dns.FallbackFilter.IpCidr, "dns.fallback-filter.ipcidr");

        if (proxyServerPolicies.Count != 0 && proxyServerNameservers.Count == 0)
        {
            throw new MihiraConfigException(
                "CONFIG_DNS_PROXY_POLICY_WITHOUT_NAMESERVER",
                "disallow empty `proxy-server-nameserver` when `proxy-server-nameserver-policy` is set");
        }

        if (!string.IsNullOrWhiteSpace(dns.FakeIpRange) && !IsIpv4Prefix(dns.FakeIpRange))
        {
            throw new MihiraConfigException("CONFIG_DNS_FAKEIP_RANGE_INVALID", "dns.fake-ip-range must be a IPv4 prefix");
        }

        if (!string.IsNullOrWhiteSpace(dns.FakeIpRange6) && !IsIpv6Prefix(dns.FakeIpRange6))
        {
            throw new MihiraConfigException("CONFIG_DNS_FAKEIP_RANGE6_INVALID", "dns.fake-ip-range6 must be a IPv6 prefix");
        }

        if (string.Equals(dns.EnhancedMode, "fake-ip", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(dns.FakeIpRange)
            && string.IsNullOrWhiteSpace(dns.FakeIpRange6))
        {
            throw new MihiraConfigException(
                "CONFIG_DNS_FAKEIP_BOTH_EMPTY",
                "disallow `fake-ip-range` and `fake-ip-range6` both empty with fake-ip mode");
        }

        return new DnsConfig
        {
            Enable = dns.Enable,
            PreferH3 = dns.PreferH3,
            IPv6 = dns.IPv6,
            IPv6Timeout = dns.IPv6Timeout,
            UseHosts = dns.UseHosts,
            UseSystemHosts = dns.UseSystemHosts,
            Listen = dns.Listen,
            EnhancedMode = dns.EnhancedMode,
            CacheAlgorithm = dns.CacheAlgorithm,
            CacheMaxSize = dns.CacheMaxSize,
            NameServers = nameServers,
            FallbackNameServers = fallbackNameServers,
            DefaultNameServers = defaultNameServers,
            ProxyServerNameServers = proxyServerNameservers,
            DirectNameServers = directNameServers,
            DirectNameServerFollowPolicy = dns.DirectNameserverFollowPolicy,
            NameServerPolicies = nameServerPolicies,
            ProxyServerPolicies = proxyServerPolicies,
            FakeIpRange = dns.FakeIpRange,
            FakeIpRange6 = dns.FakeIpRange6,
            FakeIpFilterMode = dns.FakeIpFilterMode,
            FakeIpTtl = dns.FakeIpTtl,
            FakeIpFilter = dns.FakeIpFilter.ToList(),
            FakeIpFilterMatchers = fakeIpFilterMatchers,
            FallbackFilter = new DnsFallbackFilterRuntimeConfig
            {
                GeoIp = dns.FallbackFilter.GeoIp,
                GeoIpCode = dns.FallbackFilter.GeoIpCode,
                IpCidrs = dns.FallbackFilter.IpCidr.ToList(),
                IpCidrPlans = fallbackIpCidrPlans,
                Domains = dns.FallbackFilter.Domain.ToList(),
                DomainMatchers = fallbackDomainMatchers,
                GeoSites = dns.FallbackFilter.GeoSite.ToList(),
            },
        };
    }

    private static TunRuntimeConfig ParseTun(MihomoRawConfig raw, DnsConfig dns)
    {
        var inet4 = !string.IsNullOrWhiteSpace(dns.FakeIpRange) ? PrefixToTunAddress(dns.FakeIpRange) : "198.18.0.1/30";
        return new TunRuntimeConfig
        {
            Enable = raw.Tun.Enable,
            Device = raw.Tun.Device,
            Stack = raw.Tun.Stack,
            DnsHijack = raw.Tun.DnsHijack.ToList(),
            AutoRoute = raw.Tun.AutoRoute,
            AutoDetectInterface = raw.Tun.AutoDetectInterface,
            Inet4Address = [inet4],
            Inet6Address = raw.Tun.Inet6Address.ToList(),
            RecvMsgX = raw.Tun.RecvMsgX,
            SendMsgX = raw.Tun.SendMsgX,
        };
    }

    private static TuicServerRuntimeConfig ParseTuicServer(MihomoRawConfig raw)
        => new()
        {
            Enable = raw.TuicServer.Enable,
            Listen = raw.TuicServer.Listen,
            Token = raw.TuicServer.Token.ToList(),
            Users = new Dictionary<string, string>(raw.TuicServer.Users, StringComparer.OrdinalIgnoreCase),
            Certificate = raw.TuicServer.Certificate,
            PrivateKey = raw.TuicServer.PrivateKey,
            CongestionController = raw.TuicServer.CongestionController,
            MaxIdleTime = raw.TuicServer.MaxIdleTime,
            AuthenticationTimeout = raw.TuicServer.AuthenticationTimeout,
            Alpn = raw.TuicServer.Alpn.ToList(),
            MaxUdpRelayPacketSize = raw.TuicServer.MaxUdpRelayPacketSize,
            Cwnd = raw.TuicServer.Cwnd,
        };

    private static SnifferConfig ParseSniffer(MihomoRawConfig raw)
        => new()
        {
            Enable = raw.Sniffer.Enable,
            OverrideDestination = raw.Sniffer.OverrideDestination,
            ForceDnsMapping = raw.Sniffer.ForceDnsMapping,
            ParsePureIp = raw.Sniffer.ParsePureIp,
            Sniffing = raw.Sniffer.Sniffing.ToList(),
            Sniff = raw.Sniffer.Sniff.ToDictionary(
                pair => pair.Key,
                pair => new SnifferSectionConfig
                {
                    Ports = pair.Value.Ports.ToList(),
                    OverrideDestination = pair.Value.OverrideDestination ?? raw.Sniffer.OverrideDestination,
                },
                StringComparer.OrdinalIgnoreCase),
            ForceDomain = raw.Sniffer.ForceDomain.ToList(),
            SkipSrcAddress = raw.Sniffer.SkipSrcAddress.ToList(),
            SkipDstAddress = raw.Sniffer.SkipDstAddress.ToList(),
            SkipDomain = raw.Sniffer.SkipDomain.ToList(),
            PortWhitelist = raw.Sniffer.PortWhitelist.ToList(),
        };

    private static IReadOnlyList<AuthUserConfig> ParseUsers(IEnumerable<string> records)
    {
        var users = new List<AuthUserConfig>();
        foreach (var line in records)
        {
            var index = line.IndexOf(':');
            if (index <= 0)
            {
                continue;
            }

            users.Add(new AuthUserConfig
            {
                User = line[..index],
                Password = line[(index + 1)..],
            });
        }
        return users;
    }

    private static IReadOnlyList<DnsPolicyConfig> ParseNameServerPolicies(
        IReadOnlyDictionary<string, object?> policies,
        bool respectRules,
        bool preferH3)
    {
        var results = new List<DnsPolicyConfig>();
        foreach (var pair in policies)
        {
            var servers = pair.Value switch
            {
                IEnumerable<object> enumerable => enumerable.Select(x => Convert.ToString(x) ?? string.Empty).ToList(),
                IEnumerable<string> strings => strings.ToList(),
                string single => [single],
                _ => [],
            };

            var parsedServers = MihomoDnsParser.ParseNameServers(servers, respectRules, preferH3);
            if (pair.Key.Contains(',', StringComparison.Ordinal))
            {
                foreach (var sub in pair.Key.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    results.Add(new DnsPolicyConfig
                    {
                        Matcher = sub,
                        NameServers = parsedServers,
                        MatcherPlan = ParseDnsMatcher(sub, pair.Key),
                    });
                }
            }
            else
            {
                results.Add(new DnsPolicyConfig
                {
                    Matcher = pair.Key,
                    NameServers = parsedServers,
                    MatcherPlan = ParseDnsMatcher(pair.Key, pair.Key),
                });
            }
        }

        return results;
    }

    private static IReadOnlyList<DnsMatcherPlan> ParseDnsMatchers(
        IEnumerable<string> values,
        string fieldName)
    {
        var results = new List<DnsMatcherPlan>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var value in values)
        {
            var plan = ParseDnsMatcher(value, fieldName);
            if (seen.Add(plan.Normalized))
            {
                results.Add(plan);
            }
        }

        return results;
    }

    private static DnsMatcherPlan ParseDnsMatcher(string raw, string fieldName)
    {
        var normalized = raw?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new MihiraConfigException(
                "CONFIG_DNS_MATCHER_EMPTY",
                $"{fieldName} contains empty matcher");
        }

        return new DnsMatcherPlan
        {
            Raw = raw,
            Normalized = normalized,
            Kind = normalized.Contains('*', StringComparison.Ordinal)
                ? DnsMatcherKind.Wildcard
                : DnsMatcherKind.Literal,
        };
    }

    private static IReadOnlyList<DnsIpCidrPlan> ParseDnsIpCidrs(
        IEnumerable<string> values,
        string fieldName)
    {
        var results = new List<DnsIpCidrPlan>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var value in values)
        {
            var normalized = value?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalized))
            {
                throw new MihiraConfigException(
                    "CONFIG_DNS_FALLBACK_IPCIDR_EMPTY",
                    $"{fieldName} contains empty prefix");
            }

            var addressFamily = IsIpv4Prefix(normalized)
                ? DnsAddressFamily.IPv4
                : IsIpv6Prefix(normalized)
                    ? DnsAddressFamily.IPv6
                    : throw new MihiraConfigException(
                        "CONFIG_DNS_FALLBACK_IPCIDR_INVALID",
                        $"{fieldName} contains invalid prefix: {normalized}");

            if (seen.Add(normalized))
            {
                results.Add(new DnsIpCidrPlan
                {
                    Raw = value,
                    Prefix = normalized,
                    AddressFamily = addressFamily,
                });
            }
        }

        return results;
    }

    private static void ValidateDefaultNameserversArePureIp(IEnumerable<DnsNameServerConfig> nameservers)
    {
        foreach (var ns in nameservers)
        {
            if (string.Equals(ns.Net, "system", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (IsPureIpAddressOrHostPort(ns.Addr))
            {
                continue;
            }

            if (Uri.TryCreate(ns.Addr, UriKind.Absolute, out var uri) && IsPureIpAddressOrHostPort(uri.Authority))
            {
                continue;
            }

            throw new MihiraConfigException("CONFIG_DNS_DEFAULT_NOT_PURE_IP", "default nameserver should be pure IP");
        }
    }

    private static bool IsPureIpAddressOrHostPort(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (Uri.CheckHostName(value) == UriHostNameType.IPv4 || Uri.CheckHostName(value) == UriHostNameType.IPv6)
        {
            return true;
        }

        var host = value;
        if (host.StartsWith('[', StringComparison.Ordinal) && host.Contains(']', StringComparison.Ordinal))
        {
            host = host[1..host.IndexOf(']')];
        }
        else if (host.Count(c => c == ':') == 1)
        {
            host = host[..host.LastIndexOf(':')];
        }

        return Uri.CheckHostName(host) == UriHostNameType.IPv4 || Uri.CheckHostName(host) == UriHostNameType.IPv6;
    }

    private static bool IsIpv4Prefix(string value)
    {
        var parts = value.Split('/', 2);
        return parts.Length == 2 && Uri.CheckHostName(parts[0]) == UriHostNameType.IPv4;
    }

    private static bool IsIpv6Prefix(string value)
    {
        var parts = value.Split('/', 2);
        return parts.Length == 2 && Uri.CheckHostName(parts[0]) == UriHostNameType.IPv6;
    }

    private static string PrefixToTunAddress(string prefix)
    {
        var parts = prefix.Split('/', 2);
        if (parts.Length != 2)
        {
            return "198.18.0.1/30";
        }

        return $"{parts[0]}/30";
    }

    private static void ApplyIpv6Adjustment(MihomoRawConfig raw)
    {
        if (!raw.IPv6)
        {
            raw.Dns.FakeIpRange6 = string.Empty;
            raw.Tun.Inet6Address = [];
        }
    }

    private static MihomoRawConfig Clone(MihomoRawConfig raw)
        => new()
        {
            Port = raw.Port,
            SocksPort = raw.SocksPort,
            RedirPort = raw.RedirPort,
            TProxyPort = raw.TProxyPort,
            MixedPort = raw.MixedPort,
            ShadowSocksConfig = raw.ShadowSocksConfig,
            VmessConfig = raw.VmessConfig,
            InboundTfo = raw.InboundTfo,
            InboundMptcp = raw.InboundMptcp,
            Authentication = raw.Authentication.ToList(),
            SkipAuthPrefixes = raw.SkipAuthPrefixes.ToList(),
            LanAllowedIps = raw.LanAllowedIps.ToList(),
            LanDisAllowedIps = raw.LanDisAllowedIps.ToList(),
            AllowLan = raw.AllowLan,
            BindAddress = raw.BindAddress,
            Mode = raw.Mode,
            UnifiedDelay = raw.UnifiedDelay,
            LogLevel = raw.LogLevel,
            IPv6 = raw.IPv6,
            ExternalController = raw.ExternalController,
            ExternalControllerPipe = raw.ExternalControllerPipe,
            ExternalControllerUnix = raw.ExternalControllerUnix,
            ExternalControllerTls = raw.ExternalControllerTls,
            ExternalControllerCors = new RawCorsConfig
            {
                AllowOrigins = raw.ExternalControllerCors.AllowOrigins.ToList(),
                AllowPrivateNetwork = raw.ExternalControllerCors.AllowPrivateNetwork,
            },
            ExternalUi = raw.ExternalUi,
            ExternalUiUrl = raw.ExternalUiUrl,
            ExternalUiName = raw.ExternalUiName,
            ExternalDohServer = raw.ExternalDohServer,
            Secret = raw.Secret,
            Interface = raw.Interface,
            RoutingMark = raw.RoutingMark,
            Tunnels = raw.Tunnels.Select(CloneDictionary).ToList(),
            GeoAutoUpdate = raw.GeoAutoUpdate,
            GeoUpdateInterval = raw.GeoUpdateInterval,
            GeodataMode = raw.GeodataMode,
            GeodataLoader = raw.GeodataLoader,
            GeositeMatcher = raw.GeositeMatcher,
            TcpConcurrent = raw.TcpConcurrent,
            FindProcessMode = raw.FindProcessMode,
            GlobalClientFingerprint = raw.GlobalClientFingerprint,
            GlobalUa = raw.GlobalUa,
            ETagSupport = raw.ETagSupport,
            KeepAliveIdle = raw.KeepAliveIdle,
            KeepAliveInterval = raw.KeepAliveInterval,
            DisableKeepAlive = raw.DisableKeepAlive,
            ProxyProviders = raw.ProxyProviders.ToDictionary(x => x.Key, x => CloneDictionary(x.Value), StringComparer.OrdinalIgnoreCase),
            RuleProviders = raw.RuleProviders.ToDictionary(x => x.Key, x => CloneDictionary(x.Value), StringComparer.OrdinalIgnoreCase),
            Proxies = raw.Proxies.Select(CloneDictionary).ToList(),
            ProxyGroups = raw.ProxyGroups.Select(CloneDictionary).ToList(),
            Rules = raw.Rules.ToList(),
            SubRules = raw.SubRules.ToDictionary(x => x.Key, x => x.Value.ToList(), StringComparer.OrdinalIgnoreCase),
            Listeners = raw.Listeners.Select(CloneDictionary).ToList(),
            Hosts = CloneDictionary(raw.Hosts),
            Dns = new RawDnsConfig
            {
                Enable = raw.Dns.Enable,
                PreferH3 = raw.Dns.PreferH3,
                IPv6 = raw.Dns.IPv6,
                IPv6Timeout = raw.Dns.IPv6Timeout,
                UseHosts = raw.Dns.UseHosts,
                UseSystemHosts = raw.Dns.UseSystemHosts,
                RespectRules = raw.Dns.RespectRules,
                NameServer = raw.Dns.NameServer.ToList(),
                Fallback = raw.Dns.Fallback.ToList(),
                FallbackFilter = new RawFallbackFilterConfig
                {
                    GeoIp = raw.Dns.FallbackFilter.GeoIp,
                    GeoIpCode = raw.Dns.FallbackFilter.GeoIpCode,
                    IpCidr = raw.Dns.FallbackFilter.IpCidr.ToList(),
                    Domain = raw.Dns.FallbackFilter.Domain.ToList(),
                    GeoSite = raw.Dns.FallbackFilter.GeoSite.ToList(),
                },
                Listen = raw.Dns.Listen,
                EnhancedMode = raw.Dns.EnhancedMode,
                FakeIpRange = raw.Dns.FakeIpRange,
                FakeIpRange6 = raw.Dns.FakeIpRange6,
                FakeIpFilter = raw.Dns.FakeIpFilter.ToList(),
                FakeIpFilterMode = raw.Dns.FakeIpFilterMode,
                FakeIpTtl = raw.Dns.FakeIpTtl,
                DefaultNameserver = raw.Dns.DefaultNameserver.ToList(),
                CacheAlgorithm = raw.Dns.CacheAlgorithm,
                CacheMaxSize = raw.Dns.CacheMaxSize,
                NameServerPolicy = CloneDictionary(raw.Dns.NameServerPolicy),
                ProxyServerNameserver = raw.Dns.ProxyServerNameserver.ToList(),
                ProxyServerNameserverPolicy = CloneDictionary(raw.Dns.ProxyServerNameserverPolicy),
                DirectNameserver = raw.Dns.DirectNameserver.ToList(),
                DirectNameserverFollowPolicy = raw.Dns.DirectNameserverFollowPolicy,
            },
            Ntp = new RawNtpConfig
            {
                Enable = raw.Ntp.Enable,
                Server = raw.Ntp.Server,
                Port = raw.Ntp.Port,
                Interval = raw.Ntp.Interval,
                DialerProxy = raw.Ntp.DialerProxy,
                WriteToSystem = raw.Ntp.WriteToSystem,
            },
            Tun = new RawTunConfig
            {
                Enable = raw.Tun.Enable,
                Device = raw.Tun.Device,
                Stack = raw.Tun.Stack,
                DnsHijack = raw.Tun.DnsHijack.ToList(),
                AutoRoute = raw.Tun.AutoRoute,
                AutoDetectInterface = raw.Tun.AutoDetectInterface,
                Inet6Address = raw.Tun.Inet6Address.ToList(),
                RecvMsgX = raw.Tun.RecvMsgX,
                SendMsgX = raw.Tun.SendMsgX,
            },
            TuicServer = new RawTuicServerConfig
            {
                Enable = raw.TuicServer.Enable,
                Listen = raw.TuicServer.Listen,
                Token = raw.TuicServer.Token.ToList(),
                Users = new Dictionary<string, string>(raw.TuicServer.Users, StringComparer.OrdinalIgnoreCase),
                Certificate = raw.TuicServer.Certificate,
                PrivateKey = raw.TuicServer.PrivateKey,
                CongestionController = raw.TuicServer.CongestionController,
                MaxIdleTime = raw.TuicServer.MaxIdleTime,
                AuthenticationTimeout = raw.TuicServer.AuthenticationTimeout,
                Alpn = raw.TuicServer.Alpn.ToList(),
                MaxUdpRelayPacketSize = raw.TuicServer.MaxUdpRelayPacketSize,
                Cwnd = raw.TuicServer.Cwnd,
            },
            IpTables = new RawIpTablesConfig
            {
                Enable = raw.IpTables.Enable,
                InboundInterface = raw.IpTables.InboundInterface,
                Bypass = raw.IpTables.Bypass.ToList(),
                DnsRedirect = raw.IpTables.DnsRedirect,
            },
            Experimental = new RawExperimentalConfig
            {
                QuicGoDisableGso = raw.Experimental.QuicGoDisableGso,
                QuicGoDisableEcn = raw.Experimental.QuicGoDisableEcn,
                Ip4PEnable = raw.Experimental.Ip4PEnable,
            },
            Profile = new RawProfileConfig
            {
                StoreSelected = raw.Profile.StoreSelected,
                StoreFakeIp = raw.Profile.StoreFakeIp,
            },
            GeoXUrl = new RawGeoXUrlConfig
            {
                GeoIp = raw.GeoXUrl.GeoIp,
                Mmdb = raw.GeoXUrl.Mmdb,
                Asn = raw.GeoXUrl.Asn,
                GeoSite = raw.GeoXUrl.GeoSite,
            },
            Sniffer = new RawSnifferConfig
            {
                Enable = raw.Sniffer.Enable,
                OverrideDestination = raw.Sniffer.OverrideDestination,
                Sniffing = raw.Sniffer.Sniffing.ToList(),
                ForceDomain = raw.Sniffer.ForceDomain.ToList(),
                SkipSrcAddress = raw.Sniffer.SkipSrcAddress.ToList(),
                SkipDstAddress = raw.Sniffer.SkipDstAddress.ToList(),
                SkipDomain = raw.Sniffer.SkipDomain.ToList(),
                PortWhitelist = raw.Sniffer.PortWhitelist.ToList(),
                ForceDnsMapping = raw.Sniffer.ForceDnsMapping,
                ParsePureIp = raw.Sniffer.ParsePureIp,
                Sniff = raw.Sniffer.Sniff.ToDictionary(
                    x => x.Key,
                    x => new RawSniffingSectionConfig
                    {
                        Ports = x.Value.Ports.ToList(),
                        OverrideDestination = x.Value.OverrideDestination,
                    },
                    StringComparer.OrdinalIgnoreCase),
            },
            Tls = new RawTlsConfig
            {
                Certificate = raw.Tls.Certificate,
                PrivateKey = raw.Tls.PrivateKey,
                ClientAuthType = raw.Tls.ClientAuthType,
                ClientAuthCert = raw.Tls.ClientAuthCert,
                EchKey = raw.Tls.EchKey,
                CustomTrustCertificates = raw.Tls.CustomTrustCertificates.ToList(),
            },
        };

    private static Dictionary<string, object?> CloneDictionary(IReadOnlyDictionary<string, object?> source)
        => source.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);
}
