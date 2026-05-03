using Mihira.Config.Compatibility;
using Mihira.Config.Exceptions;
using Mihira.Config.Models.Raw;

namespace Mihira.IntegrationTests;

public sealed class ConfigCompatibilityTests
{
    [Xunit.Fact]
    public void ProxyCatalog_Should_Reject_Missing_DialerProxy_Target()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.Proxies =
        [
            new Dictionary<string, object?> { ["name"] = "proxy-with-dialer", ["type"] = "socks5", ["dialer-proxy"] = "non-existent-proxy" },
        ];

        var ex = Assert.Throws<MihiraConfigException>(() => MihomoProxyCatalogParser.Parse(raw));
        Assert.Contains("not found", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void ProxyCatalog_Should_Reject_Circular_DialerProxy()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.Proxies =
        [
            new Dictionary<string, object?> { ["name"] = "proxy-a", ["type"] = "socks5", ["dialer-proxy"] = "proxy-c" },
            new Dictionary<string, object?> { ["name"] = "proxy-b", ["type"] = "socks5", ["dialer-proxy"] = "proxy-a" },
            new Dictionary<string, object?> { ["name"] = "proxy-c", ["type"] = "socks5", ["dialer-proxy"] = "proxy-a" },
        ];

        var ex = Assert.Throws<MihiraConfigException>(() => MihomoProxyCatalogParser.Parse(raw));
        Assert.Contains("circular", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void Hosts_Should_Reject_Alias_Cycle()
    {
        var hosts = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["a.test"] = "b.test",
            ["b.test"] = "a.test",
        };

        var ex = Assert.Throws<MihiraConfigException>(() => MihomoHostsParser.Parse(hosts));
        Assert.Contains("cycle", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void Loader_Should_Apply_Defaults_And_Parse_Yaml()
    {
        const string yaml = """
mixed-port: 7890
dns:
  enable: true
  nameserver:
    - 8.8.8.8
""";

        var loader = new Mihira.Config.Loaders.MihomoCompatibleConfigLoader();
        var snapshot = loader.LoadFromText(yaml, "yaml");
        var typed = Assert.IsType<Mihira.Config.Snapshots.MihomoConfigSnapshot>(snapshot);

        Assert.Equal(7890, typed.ConfigModel.General.Inbound.MixedPort);
        Assert.True(typed.ConfigModel.Dns.Enable);
        Assert.NotEmpty(typed.ConfigModel.Dns.NameServers);
        Assert.NotNull(typed.DeferredPlan);
    }

    [Xunit.Fact]
    public void Loader_Should_Build_Deferred_Plan_For_Reload_Rebuild_Stages()
    {
        const string yaml = """
proxy-providers:
  provider-a:
    type: http
    url: https://example.com/proxies.yaml
rule-providers:
  rp-a:
    type: file
    behavior: domain
    path: rules/rp-a.yaml
proxies:
  - { name: hk-01, type: socks5 }
proxy-groups:
  - { name: auto, type: select, proxies: [hk-01] }
rules:
  - DOMAIN-SUFFIX,example.com,hk-01
listeners:
  - { name: mixed-in, type: mixed, listen: 127.0.0.1:7890 }
tunnels:
  - { network: tcp, address: 127.0.0.1:9000, target: example.com:80, proxy: hk-01 }
""";

        var loader = new Mihira.Config.Loaders.MihomoCompatibleConfigLoader();
        var snapshot = Assert.IsType<Mihira.Config.Snapshots.MihomoConfigSnapshot>(loader.LoadFromText(yaml, "yaml"));
        var entries = snapshot.DeferredPlan.Entries.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);

        Assert.Equal(Mihira.Config.Models.Runtime.DeferredConfigRebuildStage.Protocols, entries["proxy-providers"].RebuildStage);
        Assert.Equal(Mihira.Config.Models.Runtime.DeferredConfigRebuildStage.Rules, entries["rule-providers"].RebuildStage);
        Assert.Equal(Mihira.Config.Models.Runtime.DeferredConfigRebuildStage.Protocols, entries["proxies"].RebuildStage);
        Assert.Equal(Mihira.Config.Models.Runtime.DeferredConfigRebuildStage.Protocols, entries["proxy-groups"].RebuildStage);
        Assert.Equal(Mihira.Config.Models.Runtime.DeferredConfigRebuildStage.Rules, entries["rules"].RebuildStage);
        Assert.Equal(Mihira.Config.Models.Runtime.DeferredConfigRebuildStage.Network, entries["listeners"].RebuildStage);
        Assert.Equal(Mihira.Config.Models.Runtime.DeferredConfigRebuildStage.Network, entries["tunnels"].RebuildStage);
        Assert.True(entries["proxy-providers"].HasEntries);
        Assert.Equal(1, entries["rule-providers"].EntryCount);
    }

    [Xunit.Fact]
    public void Loader_Should_Build_Dns_Matcher_Plans_For_FakeIp_And_NameServerPolicy()
    {
        const string yaml = """
dns:
  enable: true
  nameserver:
    - 8.8.8.8
  default-nameserver:
    - 1.1.1.1
  fake-ip-filter:
    - "*.lan"
    - "example.com"
  nameserver-policy:
    "rule-set:cn,example.com":
      - 8.8.4.4
""";

        var loader = new Mihira.Config.Loaders.MihomoCompatibleConfigLoader();
        var snapshot = (Mihira.Config.Snapshots.MihomoConfigSnapshot)loader.LoadFromText(yaml, "yaml");
        var dns = snapshot.ConfigModel.Dns;

        Assert.Equal(2, dns.FakeIpFilterMatchers.Count);
        Assert.Equal(Mihira.Config.Models.Runtime.DnsMatcherKind.Wildcard, dns.FakeIpFilterMatchers[0].Kind);
        Assert.Equal("*.lan", dns.FakeIpFilterMatchers[0].Normalized);
        Assert.Equal(Mihira.Config.Models.Runtime.DnsMatcherKind.Literal, dns.FakeIpFilterMatchers[1].Kind);
        Assert.Equal(2, dns.NameServerPolicies.Count);
        Assert.Equal("rule-set:cn", dns.NameServerPolicies[0].Matcher);
        Assert.NotNull(dns.NameServerPolicies[0].MatcherPlan);
        Assert.Equal("example.com", dns.NameServerPolicies[1].MatcherPlan!.Normalized);
    }

    [Xunit.Fact]
    public void Loader_Should_Build_Fallback_Filter_Cidr_Plans()
    {
        const string yaml = """
dns:
  enable: true
  nameserver:
    - 8.8.8.8
  default-nameserver:
    - 1.1.1.1
  fallback-filter:
    ipcidr:
      - "10.0.0.0/8"
      - "2001:db8::/32"
    domain:
      - "*.internal"
""";

        var loader = new Mihira.Config.Loaders.MihomoCompatibleConfigLoader();
        var snapshot = (Mihira.Config.Snapshots.MihomoConfigSnapshot)loader.LoadFromText(yaml, "yaml");
        var fallback = snapshot.ConfigModel.Dns.FallbackFilter;

        Assert.Equal(2, fallback.IpCidrPlans.Count);
        Assert.Equal(Mihira.Config.Models.Runtime.DnsAddressFamily.IPv4, fallback.IpCidrPlans[0].AddressFamily);
        Assert.Equal(Mihira.Config.Models.Runtime.DnsAddressFamily.IPv6, fallback.IpCidrPlans[1].AddressFamily);
        Assert.Single(fallback.DomainMatchers);
        Assert.Equal(Mihira.Config.Models.Runtime.DnsMatcherKind.Wildcard, fallback.DomainMatchers[0].Kind);
    }

    [Xunit.Fact]
    public void Loader_Should_Reject_Invalid_Fallback_Filter_IpCidr()
    {
        const string yaml = """
dns:
  enable: true
  nameserver:
    - 8.8.8.8
  default-nameserver:
    - 1.1.1.1
  fallback-filter:
    ipcidr:
      - "10.0.0.0/not-a-prefix"
""";

        var loader = new Mihira.Config.Loaders.MihomoCompatibleConfigLoader();
        var ex = Assert.Throws<MihiraConfigException>(() => loader.LoadFromText(yaml, "yaml"));
        Assert.Contains("invalid prefix", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuleCatalog_Should_Reject_Missing_SubRule_Target()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.Proxies =
        [
            new Dictionary<string, object?> { ["name"] = "DIRECT-1", ["type"] = "socks5" },
        ];
        raw.SubRules = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["sub-a"] = ["MATCH,sub-b"],
        };

        var proxies = MihomoProxyCatalogParser.Parse(raw);
        var ex = Assert.Throws<MihiraConfigException>(() => MihomoRuleCatalogParser.Parse(raw, proxies));
        Assert.Contains("sub-rule", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuleCatalog_Should_Reject_Circular_SubRules()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.Proxies =
        [
            new Dictionary<string, object?> { ["name"] = "proxy-a", ["type"] = "socks5" },
        ];
        raw.SubRules = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["sub-a"] = ["MATCH,sub-b"],
            ["sub-b"] = ["MATCH,sub-a"],
        };

        var proxies = MihomoProxyCatalogParser.Parse(raw);
        var ex = Assert.Throws<MihiraConfigException>(() => MihomoRuleCatalogParser.Parse(raw, proxies));
        Assert.Contains("circular", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuleCatalog_Should_Reject_Missing_RuleSet_Provider()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.Proxies =
        [
            new Dictionary<string, object?> { ["name"] = "proxy-a", ["type"] = "socks5" },
        ];
        raw.Rules = ["RULE-SET,missing-provider,proxy-a"];

        var proxies = MihomoProxyCatalogParser.Parse(raw);
        var ex = Assert.Throws<MihiraConfigException>(() => MihomoRuleCatalogParser.Parse(raw, proxies));
        Assert.Contains("rule set", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void ListenerCatalog_Should_Reject_Duplicate_Name()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.Listeners =
        [
            new Dictionary<string, object?> { ["name"] = "in-1", ["type"] = "mixed", ["listen"] = "0.0.0.0:7890" },
            new Dictionary<string, object?> { ["name"] = "in-1", ["type"] = "socks", ["listen"] = "0.0.0.0:7891" },
        ];

        var ex = Assert.Throws<MihiraConfigException>(() => MihomoListenerCatalogParser.Parse(raw));
        Assert.Contains("duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void ListenerCatalog_Should_Reject_Missing_Type()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.Listeners =
        [
            new Dictionary<string, object?> { ["name"] = "in-1", ["listen"] = "0.0.0.0:7890" },
        ];

        var ex = Assert.Throws<MihiraConfigException>(() => MihomoListenerCatalogParser.Parse(raw));
        Assert.Contains("missing type", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void ProxyCatalog_Should_Expand_IncludeAllProxies_And_Default_TestUrl()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.Proxies =
        [
            new Dictionary<string, object?> { ["name"] = "hk-01", ["type"] = "socks5" },
            new Dictionary<string, object?> { ["name"] = "us-01", ["type"] = "socks5" },
        ];
        raw.ProxyGroups =
        [
            new Dictionary<string, object?>
            {
                ["name"] = "auto-hk",
                ["type"] = "url-test",
                ["include-all-proxies"] = true,
                ["filter"] = "hk",
            },
        ];

        var catalog = MihomoProxyCatalogParser.Parse(raw);
        var group = catalog.Groups["auto-hk"];

        Assert.Single(group.EffectiveProxies);
        Assert.Equal("hk-01", group.EffectiveProxies[0]);
        Assert.Equal("https://www.gstatic.com/generate_204", group.EffectiveUrl);
        Assert.Equal(300, group.EffectiveIntervalSeconds);
    }

    [Xunit.Fact]
    public void ProxyCatalog_Should_Use_Provider_Healthcheck_Url_When_Group_Use_Has_No_Url()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.ProxyProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["provider-a"] = new()
            {
                ["type"] = "http",
                ["url"] = "https://example.com/proxies.yaml",
                ["health-check"] = new Dictionary<string, object?>
                {
                    ["enable"] = true,
                    ["url"] = "https://example.com/hc",
                },
            },
        };
        raw.ProxyGroups =
        [
            new Dictionary<string, object?>
            {
                ["name"] = "select-a",
                ["type"] = "select",
                ["use"] = new List<string> { "provider-a" },
            },
        ];

        var catalog = MihomoProxyCatalogParser.Parse(raw);
        var group = catalog.Groups["select-a"];

        Assert.Equal("https://example.com/hc", group.EffectiveUrl);
        Assert.Equal("provider-a", Assert.Single(group.EffectiveUseProviders));
    }

    [Xunit.Fact]
    public void ProxyCatalog_Should_Reject_Invalid_Group_Filter_Regex()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.Proxies =
        [
            new Dictionary<string, object?> { ["name"] = "hk-01", ["type"] = "socks5" },
        ];
        raw.ProxyGroups =
        [
            new Dictionary<string, object?>
            {
                ["name"] = "auto-hk",
                ["type"] = "url-test",
                ["include-all-proxies"] = true,
                ["filter"] = "[invalid",
            },
        ];

        var ex = Assert.Throws<MihiraConfigException>(() => MihomoProxyCatalogParser.Parse(raw));
        Assert.Contains("invalid filter regex", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void ProxyCatalog_Should_Preserve_Provider_Override_Plan()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.ProxyProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["provider-a"] = new()
            {
                ["type"] = "http",
                ["url"] = "https://example.com/proxies.yaml",
                ["override"] = new Dictionary<string, object?>
                {
                    ["additional-prefix"] = "HK-",
                    ["proxy-name"] = new List<object?>
                    {
                        new Dictionary<string, object?> { ["pattern"] = "香港", ["target"] = "HK" },
                    },
                },
            },
        };

        var catalog = MihomoProxyCatalogParser.Parse(raw);
        var provider = catalog.Providers["provider-a"];

        Assert.Equal("HK-", provider.Override.AdditionalPrefix);
        Assert.Single(provider.Override.ProxyNameRules);
        Assert.Equal("香港", provider.Override.ProxyNameRules[0].Pattern);
        Assert.Equal("HK", provider.Override.ProxyNameRules[0].Target);
    }

    [Xunit.Fact]
    public void RuleProvider_Should_Reject_Unsupported_Behavior_CaseSensitive()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.RuleProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["rp-1"] = new()
            {
                ["type"] = "file",
                ["behavior"] = "Domain", // Mihomo 严格要求小写 domain/ipcidr/classical
                ["format"] = "yaml",
                ["path"] = "rules/rp.yaml",
            },
        };

        var proxies = MihomoProxyCatalogParser.Parse(raw);
        var ex = Assert.Throws<MihiraConfigException>(() => MihomoRuleCatalogParser.Parse(raw, proxies));
        Assert.Contains("unsupported behavior", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuleProvider_Should_Build_Http_FetchPlan_With_Default_Hash_Path()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.RuleProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["rp-1"] = new()
            {
                ["type"] = "http",
                ["behavior"] = "domain",
                ["format"] = "yaml",
                ["url"] = "https://example.com/rules.yaml",
                ["interval"] = 600,
            },
        };

        var proxies = MihomoProxyCatalogParser.Parse(raw);
        var catalog = MihomoRuleCatalogParser.Parse(raw, proxies);
        var rp = catalog.Providers["rp-1"];

        Assert.Equal("http", rp.FetchPlan.VehicleType);
        Assert.True(rp.FetchPlan.UsesRemoteSource);
        Assert.Contains("rules/", rp.FetchPlan.ResolvedPath, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(600, rp.FetchPlan.RefreshIntervalSeconds);
        Assert.NotNull(rp.BehaviorPlan);
        Assert.Equal(Mihira.Config.Models.Runtime.RuleProviderBehaviorKind.Domain, rp.BehaviorPlan!.Kind);
        Assert.NotNull(rp.SourcePlan);
        Assert.True(rp.SourcePlan!.UsesRemoteUrl);
        Assert.False(rp.SourcePlan.UsesLocalPath);
    }

    [Xunit.Fact]
    public void RuleProvider_File_Should_Expose_FileWatcher_Lifecycle()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.RuleProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["rp-file"] = new()
            {
                ["type"] = "file",
                ["behavior"] = "domain",
                ["format"] = "yaml",
                ["path"] = "rules/direct.yaml",
            },
        };

        var proxies = MihomoProxyCatalogParser.Parse(raw);
        var catalog = MihomoRuleCatalogParser.Parse(raw, proxies);
        var provider = catalog.Providers["rp-file"];
        var plan = provider.FetchPlan;

        Assert.True(plan.Lifecycle.InitialReadsLocalFileFirst);
        Assert.True(plan.Lifecycle.WatchesFileChanges);
        Assert.False(plan.Lifecycle.StartsPollingLoop);
        Assert.True(plan.PathSafety.RequiresSafePathCheck);
        Assert.NotNull(provider.SourcePlan);
        Assert.True(provider.SourcePlan!.UsesLocalPath);
        Assert.False(provider.SourcePlan.UsesRemoteUrl);
    }

    [Xunit.Fact]
    public void RuleProvider_Should_Build_Header_And_Inline_Source_Plans()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.RuleProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["rp-inline"] = new()
            {
                ["type"] = "inline",
                ["behavior"] = "classical",
                ["payload"] = new List<string> { "DOMAIN-SUFFIX,example.com,DIRECT" },
                ["header"] = new Dictionary<string, object?>
                {
                    ["User-Agent"] = "mihira-test",
                    ["X-Test"] = new List<string> { "a", "b" },
                },
            },
        };

        var proxies = MihomoProxyCatalogParser.Parse(raw);
        var catalog = MihomoRuleCatalogParser.Parse(raw, proxies);
        var provider = catalog.Providers["rp-inline"];

        Assert.NotNull(provider.BehaviorPlan);
        Assert.Equal(Mihira.Config.Models.Runtime.RuleProviderBehaviorKind.Classical, provider.BehaviorPlan!.Kind);
        Assert.NotNull(provider.SourcePlan);
        Assert.True(provider.SourcePlan!.UsesInlinePayload);
        Assert.False(provider.SourcePlan.UsesRemoteUrl);
        Assert.False(provider.SourcePlan.UsesLocalPath);
        Assert.NotNull(provider.HeaderPlan);
        Assert.Equal(2, provider.HeaderPlan!.EntryCount);
        Assert.Contains("User-Agent", provider.HeaderPlan.HeaderNames);
        Assert.Contains("X-Test", provider.HeaderPlan.HeaderNames);
    }

    [Xunit.Fact]
    public void RuleProvider_Should_Reject_Unsafe_Absolute_Path()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.RuleProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["rp-file"] = new()
            {
                ["type"] = "file",
                ["behavior"] = "domain",
                ["format"] = "yaml",
                ["path"] = "/etc/passwd",
            },
        };

        var proxies = MihomoProxyCatalogParser.Parse(raw);
        var ex = Assert.Throws<MihiraConfigException>(() => MihomoRuleCatalogParser.Parse(raw, proxies));
        Assert.Contains("unsafe", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void ProxyProvider_Http_Should_Expose_Polling_Lifecycle()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.ProxyProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["provider-a"] = new()
            {
                ["type"] = "http",
                ["url"] = "https://example.com/proxies.yaml",
                ["interval"] = 120,
            },
        };

        var catalog = MihomoProxyCatalogParser.Parse(raw);
        var plan = catalog.Providers["provider-a"].FetchPlan;

        Assert.True(plan.Lifecycle.InitialReadsLocalFileFirst);
        Assert.True(plan.Lifecycle.FallbackToRemoteOnInitialFailure);
        Assert.True(plan.Lifecycle.StartsPollingLoop);
        Assert.True(plan.Lifecycle.UsesBackoffRetry);
        Assert.Equal(10, plan.Lifecycle.MinBackoffSeconds);
        Assert.Equal(120, plan.Lifecycle.MaxBackoffSeconds);
    }

    [Xunit.Fact]
    public void ProxyProvider_Should_Parse_ExcludeTypes_By_Pipe()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.ProxyProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["provider-a"] = new()
            {
                ["type"] = "http",
                ["url"] = "https://example.com/proxies.yaml",
                ["exclude-type"] = "ss|vmess|vless",
            },
        };

        var catalog = MihomoProxyCatalogParser.Parse(raw);
        var provider = catalog.Providers["provider-a"];

        Assert.Equal(3, provider.ExcludeTypes.Count);
        Assert.Contains("ss", provider.ExcludeTypes);
        Assert.Contains("vmess", provider.ExcludeTypes);
        Assert.Contains("vless", provider.ExcludeTypes);
        Assert.Equal(provider.ExcludeTypes, provider.ParsePipeline.ExcludeTypes);
        Assert.NotNull(provider.ExcludeTypePlan);
        Assert.Equal("ss|vmess|vless", provider.ExcludeTypePlan!.Raw);
    }

    [Xunit.Fact]
    public void ProxyProvider_Should_Build_Filter_Plans()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.ProxyProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["provider-a"] = new()
            {
                ["type"] = "http",
                ["url"] = "https://example.com/proxies.yaml",
                ["filter"] = "HK`JP",
                ["exclude-filter"] = "TEST",
            },
        };

        var catalog = MihomoProxyCatalogParser.Parse(raw);
        var provider = catalog.Providers["provider-a"];

        Assert.NotNull(provider.FilterPlan);
        Assert.Equal("HK`JP", provider.FilterPlan!.Raw);
        Assert.Equal(2, provider.FilterPlan.Expressions.Count);
        Assert.NotNull(provider.ExcludeFilterPlan);
        Assert.Equal("TEST", provider.ExcludeFilterPlan!.Raw);
        Assert.Single(provider.ExcludeFilterPlan.Expressions);
        Assert.NotNull(provider.ParsePipeline.FilterPlan);
        Assert.NotNull(provider.ParsePipeline.ExcludeFilterPlan);
    }

    [Xunit.Fact]
    public void ProxyProvider_File_Should_Reject_Unsafe_Absolute_Path()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.ProxyProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["provider-a"] = new()
            {
                ["type"] = "file",
                ["path"] = "/etc/passwd",
            },
        };

        var ex = Assert.Throws<MihiraConfigException>(() => MihomoProxyCatalogParser.Parse(raw));
        Assert.Contains("unsafe", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void ProxyGroup_Should_Create_Provider_HealthCheck_Registration_Plan_When_Use_Has_Explicit_Url()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.ProxyProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["provider-a"] = new()
            {
                ["type"] = "http",
                ["url"] = "https://example.com/proxies.yaml",
            },
        };
        raw.ProxyGroups =
        [
            new Dictionary<string, object?>
            {
                ["name"] = "url-test-a",
                ["type"] = "url-test",
                ["use"] = new List<string> { "provider-a" },
                ["url"] = "https://cp.cloudflare.com/generate_204",
                ["filter"] = "HK`JP",
                ["interval"] = 180,
                ["expected-status"] = "200-299",
            },
        ];

        var catalog = MihomoProxyCatalogParser.Parse(raw);
        var group = catalog.Groups["url-test-a"];

        Assert.True(group.RegistersHealthCheckToProviders);
        Assert.NotNull(group.ProviderHealthCheckRegistration);
        Assert.Equal("https://cp.cloudflare.com/generate_204", group.ProviderHealthCheckRegistration!.Url);
        Assert.Equal("200-299", group.ProviderHealthCheckRegistration.ExpectedStatus);
        Assert.NotNull(group.ProviderHealthCheckRegistration.ExpectedStatusPlan);
        Assert.Equal(Mihira.Config.Models.Runtime.HttpStatusExpectationKind.Range, group.ProviderHealthCheckRegistration.ExpectedStatusPlan!.Kind);
        Assert.Equal(180, group.ProviderHealthCheckRegistration.IntervalSeconds);
        Assert.Contains("provider-a", group.ProviderHealthCheckRegistration.TargetProviders);
        Assert.Equal(2, group.ProviderHealthCheckRegistration.FilterRegexes.Count);
        Assert.NotNull(group.ProviderHealthCheckRegistration.FilterPlan);
        Assert.NotNull(group.ExpectedStatusPlan);
        Assert.Equal(Mihira.Config.Models.Runtime.HttpStatusExpectationKind.Range, group.ExpectedStatusPlan!.Kind);
        Assert.NotNull(group.EffectiveExpectedStatusPlan);
    }

    [Xunit.Fact]
    public void ProxyProvider_HealthCheck_Should_Parse_ExpectedStatus_Plan()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.ProxyProviders = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase)
        {
            ["provider-a"] = new()
            {
                ["type"] = "http",
                ["url"] = "https://example.com/proxies.yaml",
                ["health-check"] = new Dictionary<string, object?>
                {
                    ["enable"] = true,
                    ["url"] = "https://example.com/hc",
                    ["expected-status"] = "204",
                },
            },
        };

        var catalog = MihomoProxyCatalogParser.Parse(raw);
        var provider = catalog.Providers["provider-a"];

        Assert.NotNull(provider.HealthCheck.ExpectedStatusPlan);
        Assert.Equal(Mihira.Config.Models.Runtime.HttpStatusExpectationKind.Single, provider.HealthCheck.ExpectedStatusPlan!.Kind);
        Assert.Equal(204, provider.HealthCheck.ExpectedStatusPlan.StartStatusCode);
    }

    [Xunit.Fact]
    public void ProxyGroup_Should_Reject_Invalid_ExpectedStatus()
    {
        var raw = MihomoConfigDefaults.Create();
        raw.Proxies =
        [
            new Dictionary<string, object?> { ["name"] = "hk-01", ["type"] = "socks5" },
        ];
        raw.ProxyGroups =
        [
            new Dictionary<string, object?>
            {
                ["name"] = "auto-hk",
                ["type"] = "url-test",
                ["proxies"] = new List<string> { "hk-01" },
                ["expected-status"] = "700-200",
            },
        ];

        var ex = Assert.Throws<MihiraConfigException>(() => MihomoProxyCatalogParser.Parse(raw));
        Assert.Contains("expected-status", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
