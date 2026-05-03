using Mihira.Config.Models.Raw;

namespace Mihira.Config.Compatibility;

/// <summary>
/// Mihomo 默认配置映射。
/// <para>
/// 当前默认值严格来源于基线提交 `a84724665eb7f989809abe463c05f5723bd24975` 的 `config.DefaultRawConfig()`。
/// </para>
/// </summary>
public static class MihomoConfigDefaults
{
    public static MihomoRawConfig Create()
        => new()
        {
            AllowLan = false,
            BindAddress = "*",
            LanAllowedIps = ["0.0.0.0/0", "::/0"],
            IPv6 = true,
            Mode = "rule",
            GeoAutoUpdate = false,
            GeoUpdateInterval = 24,
            GeodataMode = false,
            GeodataLoader = "memconservative",
            UnifiedDelay = false,
            Authentication = [],
            LogLevel = "info",
            Hosts = new Dictionary<string, object?>(),
            Rules = [],
            Proxies = [],
            ProxyGroups = [],
            TcpConcurrent = false,
            FindProcessMode = "strict",
            GlobalUa = "clash.meta/unknown",
            ETagSupport = true,
            Dns = new RawDnsConfig
            {
                Enable = false,
                IPv6 = false,
                UseHosts = true,
                UseSystemHosts = true,
                IPv6Timeout = 100,
                EnhancedMode = "redir-host",
                FakeIpRange = "198.18.0.1/16",
                FakeIpTtl = 1,
                FallbackFilter = new RawFallbackFilterConfig
                {
                    GeoIp = true,
                    GeoIpCode = "CN",
                    IpCidr = [],
                    GeoSite = [],
                },
                DefaultNameserver = ["114.114.114.114", "223.5.5.5", "8.8.8.8", "1.0.0.1"],
                NameServer = ["https://doh.pub/dns-query", "tls://223.5.5.5:853"],
                FakeIpFilter = ["dns.msftnsci.com", "www.msftnsci.com", "www.msftconnecttest.com"],
                FakeIpFilterMode = "blacklist",
            },
            Ntp = new RawNtpConfig
            {
                Enable = false,
                WriteToSystem = false,
                Server = "time.apple.com",
                Port = 123,
                Interval = 30,
            },
            Tun = new RawTunConfig
            {
                Enable = false,
                Device = string.Empty,
                Stack = "gvisor",
                DnsHijack = ["0.0.0.0:53"],
                AutoRoute = true,
                AutoDetectInterface = true,
                Inet6Address = ["fdfe:dcba:9876::1/126"],
                RecvMsgX = true,
                SendMsgX = false,
            },
            TuicServer = new RawTuicServerConfig
            {
                Enable = false,
                Listen = string.Empty,
                Token = [],
                Users = [],
                Certificate = string.Empty,
                PrivateKey = string.Empty,
                CongestionController = string.Empty,
                MaxIdleTime = 15000,
                AuthenticationTimeout = 1000,
                Alpn = ["h3"],
                MaxUdpRelayPacketSize = 1500,
            },
            IpTables = new RawIpTablesConfig
            {
                Enable = false,
                InboundInterface = "lo",
                Bypass = [],
                DnsRedirect = true,
            },
            Experimental = new RawExperimentalConfig
            {
                QuicGoDisableEcn = true,
            },
            Profile = new RawProfileConfig
            {
                StoreSelected = true,
            },
            GeoXUrl = new RawGeoXUrlConfig
            {
                Mmdb = "https://github.com/MetaCubeX/meta-rules-dat/releases/download/latest/geoip.metadb",
                Asn = "https://github.com/MetaCubeX/meta-rules-dat/releases/download/latest/GeoLite2-ASN.mmdb",
                GeoIp = "https://github.com/MetaCubeX/meta-rules-dat/releases/download/latest/geoip.dat",
                GeoSite = "https://github.com/MetaCubeX/meta-rules-dat/releases/download/latest/geosite.dat",
            },
            Sniffer = new RawSnifferConfig
            {
                Enable = false,
                Sniff = [],
                ForceDomain = [],
                SkipDomain = [],
                PortWhitelist = [],
                ForceDnsMapping = true,
                ParsePureIp = true,
                OverrideDestination = true,
            },
            ExternalUiUrl = "https://github.com/MetaCubeX/metacubexd/archive/refs/heads/gh-pages.zip",
            ExternalControllerCors = new RawCorsConfig
            {
                AllowOrigins = ["*"],
                AllowPrivateNetwork = true,
            },
        };
}

