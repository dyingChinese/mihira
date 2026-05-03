using Mihira.Config.Models.Runtime;
using Mihira.Rules.Models;
using Mihira.Rules.Parsing;

namespace Mihira.IntegrationTests;

public sealed class RulesRuntimeCatalogTests
{
    [Xunit.Fact]
    public void RuntimeCatalog_Should_Map_RuleSet_Params()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase)
            {
                ["apple"] = new()
                {
                    Name = "apple",
                    Type = "inline",
                    Behavior = "domain",
                    Format = "yaml",
                    Path = string.Empty,
                    Url = string.Empty,
                    Proxy = string.Empty,
                    IntervalSeconds = 0,
                    SizeLimit = 0,
                    Payload = ["apple.com"],
                    Header = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
                    FetchPlan = new RuleProviderFetchPlanConfig
                    {
                        VehicleType = "inline",
                        SupportsUpdate = false,
                        UsesRemoteSource = false,
                        UsesInlinePayload = true,
                        UsesFallbackPayload = false,
                        ResolvedPath = string.Empty,
                        SourceUrl = string.Empty,
                        RefreshIntervalSeconds = 0,
                        DownloadProxy = string.Empty,
                        SizeLimit = 0,
                        Lifecycle = new ProviderLifecyclePlanConfig
                        {
                            InitialReadsLocalFileFirst = false,
                            FallbackToRemoteOnInitialFailure = false,
                            WritesCacheOnRemoteUpdate = false,
                            WatchesFileChanges = false,
                            StartsPollingLoop = false,
                            UsesBackoffRetry = false,
                            MinBackoffSeconds = 0,
                            MaxBackoffSeconds = 0,
                        },
                        PathSafety = new PathSafetyPlanConfig
                        {
                            RequiresSafePathCheck = false,
                            RejectsAbsolutePathOutsideSafeRoots = false,
                            HomeRootPlaceholder = "${mihira.home}",
                            AllowedRootPlaceholders = ["${mihira.home}"],
                            OriginalPath = string.Empty,
                            ResolvedPath = string.Empty,
                        },
                    },
                    RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
                },
            },
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "RULE-SET,apple,Proxy-A,src,no-resolve",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "RULE-SET",
                    Payload = "apple",
                    Target = "Proxy-A",
                    Parameters = ["src", "no-resolve"],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = ["apple"],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var runtime = MihomoRuleRuntimeCatalogBuilder.Build(catalog);
        var node = Assert.IsType<RuleSetReferenceNode>(Assert.Single(runtime.TopLevelRules));

        Assert.Equal(RuleKind.RuleSet, node.Kind);
        Assert.True(node.IsSourceMode);
        Assert.True(node.NoResolveIp);
        Assert.Equal("apple", node.RuleProviderName);
        Assert.NotNull(node.Provider);
        Assert.Equal(RuleProviderStrategyKind.Domain, node.Provider!.StrategyPlan.Kind);
        Assert.Single(node.Provider.DomainEntries);
        Assert.Equal("apple.com", node.Provider.DomainEntries[0]);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Extract_And_Child_Expressions()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "AND,(DOMAIN,foo.com),(DST-PORT,443),Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "AND",
                    Payload = "(DOMAIN,foo.com),(DST-PORT,443)",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var runtime = MihomoRuleRuntimeCatalogBuilder.Build(catalog);
        var node = Assert.IsType<LogicRuleNode>(Assert.Single(runtime.TopLevelRules));

        Assert.Equal(RuleKind.And, node.Kind);
        Assert.Equal(2, node.ChildRuleExpressions.Count);
        Assert.Equal("DOMAIN,foo.com", node.ChildRuleExpressions[0]);
        Assert.Equal("DST-PORT,443", node.ChildRuleExpressions[1]);
        Assert.Equal(2, node.ChildNodes.Count);
        Assert.IsType<AtomicRuleNode>(node.ChildNodes[0]);
        Assert.IsType<RangeRuleNode>(node.ChildNodes[1]);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Not_With_Multiple_Children()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "NOT,(DOMAIN,foo.com),(DST-PORT,443),Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "NOT",
                    Payload = "(DOMAIN,foo.com),(DST-PORT,443)",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("NOT rule must contain one rule", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_And_With_One_Child()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "AND,(DOMAIN,foo.com),Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "AND",
                    Payload = "(DOMAIN,foo.com)",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("at least two rules", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Or_With_One_Child()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "OR,(DOMAIN,foo.com),Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "OR",
                    Payload = "(DOMAIN,foo.com)",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("at least two rules", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Invalid_DomainRegex()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "DOMAIN-REGEX,[invalid,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "DOMAIN-REGEX",
                    Payload = "[invalid",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Empty_DomainRegex()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "DOMAIN-REGEX,   ,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "DOMAIN-REGEX",
                    Payload = "   ",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("regex payload", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Empty_Domain_Payload()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "DOMAIN,   ,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "DOMAIN",
                    Payload = "   ",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("domain payload", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Empty_DomainWildcard_Payload()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "DOMAIN-WILDCARD,   ,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "DOMAIN-WILDCARD",
                    Payload = "   ",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("domain payload", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Annotate_GeoIp_Source_And_NoResolve_Semantics()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "GEOIP,CN,Proxy-A,src",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "GEOIP",
                    Payload = "CN",
                    Target = "Proxy-A",
                    Parameters = ["src"],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var runtime = MihomoRuleRuntimeCatalogBuilder.Build(catalog);
        var node = Assert.IsType<AddressRuleNode>(Assert.Single(runtime.TopLevelRules));

        Assert.True(node.IsSourceScope);
        Assert.True(node.NoResolveIp);
        Assert.True(node.RequiresGeoData);
        Assert.Equal("cn", node.NormalizedPayload);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Empty_InName_Segment()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "IN-NAME,foo//bar,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "IN-NAME",
                    Payload = "foo//bar",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Create_ProcessRuleNode_For_ProcessRegex()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "PROCESS-NAME-REGEX,chrome.*,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "PROCESS-NAME-REGEX",
                    Payload = "chrome.*",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var runtime = MihomoRuleRuntimeCatalogBuilder.Build(catalog);
        var node = Assert.IsType<ProcessRuleNode>(Assert.Single(runtime.TopLevelRules));

        Assert.True(node.RequiresProcessLookup);
        Assert.True(node.IsRegex);
        Assert.False(node.IsWildcard);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Empty_ProcessNameRegex_Payload()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "PROCESS-NAME-REGEX,   ,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "PROCESS-NAME-REGEX",
                    Payload = "   ",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("regex payload", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Empty_ProcessName_Payload()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "PROCESS-NAME,   ,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "PROCESS-NAME",
                    Payload = "   ",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("process payload", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Create_RangeRuleNode_For_Dscp()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "DSCP,1-3,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "DSCP",
                    Payload = "1-3",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var runtime = MihomoRuleRuntimeCatalogBuilder.Build(catalog);
        var node = Assert.IsType<RangeRuleNode>(Assert.Single(runtime.TopLevelRules));

        Assert.Single(node.Ranges);
        Assert.Equal<ulong>(1, node.Ranges[0].Start);
        Assert.Equal<ulong>(3, node.Ranges[0].End);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Create_InboundRuleNode_For_InType()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "IN-TYPE,socks/http,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "IN-TYPE",
                    Payload = "socks/http",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var runtime = MihomoRuleRuntimeCatalogBuilder.Build(catalog);
        var node = Assert.IsType<InboundRuleNode>(Assert.Single(runtime.TopLevelRules));

        Assert.Equal("SOCKS/HTTP", node.NormalizedPayload);
        Assert.Equal(2, node.Values.Count);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Create_NetworkRuleNode_For_Network()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "NETWORK,udp,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "NETWORK",
                    Payload = "udp",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var runtime = MihomoRuleRuntimeCatalogBuilder.Build(catalog);
        var node = Assert.IsType<NetworkRuleNode>(Assert.Single(runtime.TopLevelRules));

        Assert.Equal("UDP", node.NormalizedNetwork);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Create_AddressRuleNode_For_SrcIpSuffix()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "SRC-IP-SUFFIX,.42,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "SRC-IP-SUFFIX",
                    Payload = ".42",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var runtime = MihomoRuleRuntimeCatalogBuilder.Build(catalog);
        var node = Assert.IsType<AddressRuleNode>(Assert.Single(runtime.TopLevelRules));

        Assert.True(node.IsSourceScope);
        Assert.True(node.NoResolveIp);
        Assert.Equal(".42", node.NormalizedPayload);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Map_IpCidr6_To_AddressRuleNode()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "IP-CIDR6,2001:db8::/32,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "IP-CIDR6",
                    Payload = "2001:db8::/32",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var runtime = MihomoRuleRuntimeCatalogBuilder.Build(catalog);
        var node = Assert.IsType<AddressRuleNode>(Assert.Single(runtime.TopLevelRules));

        Assert.Equal(RuleKind.IpCidr, node.Kind);
        Assert.False(node.IsSourceScope);
        Assert.Equal("2001:db8::/32", node.NormalizedPayload);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Empty_IpSuffix()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "IP-SUFFIX,   ,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "IP-SUFFIX",
                    Payload = "   ",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("suffix", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Invalid_IpAsn()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "IP-ASN,not-a-number,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "IP-ASN",
                    Payload = "not-a-number",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("asn", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Empty_GeoIp()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "GEOIP,   ,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "GEOIP",
                    Payload = "   ",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("geoip", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Empty_GeoSite()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase),
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules =
            [
                new ParsedRuleConfig
                {
                    RawText = "GEOSITE,   ,Proxy-A",
                    Index = 0,
                    FormatScope = "rules",
                    Type = "GEOSITE",
                    Payload = "   ",
                    Target = "Proxy-A",
                    Parameters = [],
                    TargetKind = "proxy",
                    ReferencedRuleProviders = [],
                    IsTopLevelWrapped = true,
                },
            ],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("geosite", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Expose_Classical_Strategy_Restrictions()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase)
            {
                ["rp-classical"] = new()
                {
                    Name = "rp-classical",
                    Type = "inline",
                    Behavior = "classical",
                    Format = "yaml",
                    Path = string.Empty,
                    Url = string.Empty,
                    Proxy = string.Empty,
                    IntervalSeconds = 0,
                    SizeLimit = 0,
                    Payload = ["DOMAIN,example.com,DIRECT"],
                    Header = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
                    FetchPlan = new RuleProviderFetchPlanConfig
                    {
                        VehicleType = "inline",
                        SupportsUpdate = false,
                        UsesRemoteSource = false,
                        UsesInlinePayload = true,
                        UsesFallbackPayload = false,
                        ResolvedPath = string.Empty,
                        SourceUrl = string.Empty,
                        RefreshIntervalSeconds = 0,
                        DownloadProxy = string.Empty,
                        SizeLimit = 0,
                        Lifecycle = new ProviderLifecyclePlanConfig
                        {
                            InitialReadsLocalFileFirst = false,
                            FallbackToRemoteOnInitialFailure = false,
                            WritesCacheOnRemoteUpdate = false,
                            WatchesFileChanges = false,
                            StartsPollingLoop = false,
                            UsesBackoffRetry = false,
                            MinBackoffSeconds = 0,
                            MaxBackoffSeconds = 0,
                        },
                        PathSafety = new PathSafetyPlanConfig
                        {
                            RequiresSafePathCheck = false,
                            RejectsAbsolutePathOutsideSafeRoots = false,
                            HomeRootPlaceholder = "${mihira.home}",
                            AllowedRootPlaceholders = ["${mihira.home}"],
                            OriginalPath = string.Empty,
                            ResolvedPath = string.Empty,
                        },
                    },
                    RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
                },
            },
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules = [],
        };

        var runtime = MihomoRuleRuntimeCatalogBuilder.Build(catalog);
        var provider = runtime.Providers.Providers["rp-classical"];

        Assert.Equal(RuleProviderStrategyKind.Classical, provider.StrategyPlan.Kind);
        Assert.Contains(RuleKind.Match, provider.StrategyPlan.UnsupportedRuleKinds);
        Assert.Contains(RuleKind.RuleSet, provider.StrategyPlan.UnsupportedRuleKinds);
        Assert.Contains(RuleKind.SubRules, provider.StrategyPlan.UnsupportedRuleKinds);
        Assert.Single(provider.ClassicalRuleNodes);
        Assert.IsType<AtomicRuleNode>(provider.ClassicalRuleNodes[0]);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Unsupported_Classical_Provider_Payload()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase)
            {
                ["rp-classical"] = new()
                {
                    Name = "rp-classical",
                    Type = "inline",
                    Behavior = "classical",
                    BehaviorPlan = new RuleProviderBehaviorPlan
                    {
                        Raw = "classical",
                        Kind = RuleProviderBehaviorKind.Classical,
                    },
                    Format = "yaml",
                    Path = string.Empty,
                    Url = string.Empty,
                    Proxy = string.Empty,
                    IntervalSeconds = 0,
                    SizeLimit = 0,
                    Payload = ["MATCH,DIRECT"],
                    SourcePlan = new ProviderSourcePlan
                    {
                        VehicleType = "inline",
                        UsesLocalPath = false,
                        UsesRemoteUrl = false,
                        UsesInlinePayload = true,
                        Path = null,
                        Url = null,
                    },
                    Header = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
                    FetchPlan = new RuleProviderFetchPlanConfig
                    {
                        VehicleType = "inline",
                        SupportsUpdate = false,
                        UsesRemoteSource = false,
                        UsesInlinePayload = true,
                        UsesFallbackPayload = false,
                        ResolvedPath = string.Empty,
                        SourceUrl = string.Empty,
                        RefreshIntervalSeconds = 0,
                        DownloadProxy = string.Empty,
                        SizeLimit = 0,
                        Lifecycle = new ProviderLifecyclePlanConfig
                        {
                            InitialReadsLocalFileFirst = false,
                            FallbackToRemoteOnInitialFailure = false,
                            WritesCacheOnRemoteUpdate = false,
                            WatchesFileChanges = false,
                            StartsPollingLoop = false,
                            UsesBackoffRetry = false,
                            MinBackoffSeconds = 0,
                            MaxBackoffSeconds = 0,
                        },
                        PathSafety = new PathSafetyPlanConfig
                        {
                            RequiresSafePathCheck = false,
                            RejectsAbsolutePathOutsideSafeRoots = false,
                            HomeRootPlaceholder = "${mihira.home}",
                            AllowedRootPlaceholders = ["${mihira.home}"],
                            OriginalPath = string.Empty,
                            ResolvedPath = string.Empty,
                        },
                    },
                    RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
                },
            },
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules = [],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("unsupported rule type", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Reject_Unsupported_Classical_Provider_Payload_Inside_Logic_Expression()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase)
            {
                ["rp-classical"] = new()
                {
                    Name = "rp-classical",
                    Type = "inline",
                    Behavior = "classical",
                    BehaviorPlan = new RuleProviderBehaviorPlan
                    {
                        Raw = "classical",
                        Kind = RuleProviderBehaviorKind.Classical,
                    },
                    Format = "yaml",
                    Path = string.Empty,
                    Url = string.Empty,
                    Proxy = string.Empty,
                    IntervalSeconds = 0,
                    SizeLimit = 0,
                    Payload = ["AND,(DOMAIN-SUFFIX,example.org),(RULE-SET,apple),DIRECT"],
                    SourcePlan = new ProviderSourcePlan
                    {
                        VehicleType = "inline",
                        UsesLocalPath = false,
                        UsesRemoteUrl = false,
                        UsesInlinePayload = true,
                        Path = null,
                        Url = null,
                    },
                    Header = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
                    FetchPlan = new RuleProviderFetchPlanConfig
                    {
                        VehicleType = "inline",
                        SupportsUpdate = false,
                        UsesRemoteSource = false,
                        UsesInlinePayload = true,
                        UsesFallbackPayload = false,
                        ResolvedPath = string.Empty,
                        SourceUrl = string.Empty,
                        RefreshIntervalSeconds = 0,
                        DownloadProxy = string.Empty,
                        SizeLimit = 0,
                        Lifecycle = new ProviderLifecyclePlanConfig
                        {
                            InitialReadsLocalFileFirst = false,
                            FallbackToRemoteOnInitialFailure = false,
                            WritesCacheOnRemoteUpdate = false,
                            WatchesFileChanges = false,
                            StartsPollingLoop = false,
                            UsesBackoffRetry = false,
                            MinBackoffSeconds = 0,
                            MaxBackoffSeconds = 0,
                        },
                        PathSafety = new PathSafetyPlanConfig
                        {
                            RequiresSafePathCheck = false,
                            RejectsAbsolutePathOutsideSafeRoots = false,
                            HomeRootPlaceholder = "${mihira.home}",
                            AllowedRootPlaceholders = ["${mihira.home}"],
                            OriginalPath = string.Empty,
                            ResolvedPath = string.Empty,
                        },
                    },
                    RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
                },
            },
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules = [],
        };

        var ex = Assert.Throws<MihiraRuleParseException>(() => MihomoRuleRuntimeCatalogBuilder.Build(catalog));
        Assert.Contains("unsupported rule type", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RULE-SET", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Xunit.Fact]
    public void RuntimeCatalog_Should_Prebuilt_Classical_Provider_Logic_Payload()
    {
        var catalog = new RuleCatalogConfig
        {
            Providers = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase)
            {
                ["rp-classical"] = new()
                {
                    Name = "rp-classical",
                    Type = "inline",
                    Behavior = "classical",
                    BehaviorPlan = new RuleProviderBehaviorPlan
                    {
                        Raw = "classical",
                        Kind = RuleProviderBehaviorKind.Classical,
                    },
                    Format = "yaml",
                    Path = string.Empty,
                    Url = string.Empty,
                    Proxy = string.Empty,
                    IntervalSeconds = 0,
                    SizeLimit = 0,
                    Payload = ["AND,(DOMAIN-SUFFIX,example.org),(DST-PORT,8443),DIRECT"],
                    SourcePlan = new ProviderSourcePlan
                    {
                        VehicleType = "inline",
                        UsesLocalPath = false,
                        UsesRemoteUrl = false,
                        UsesInlinePayload = true,
                        Path = null,
                        Url = null,
                    },
                    Header = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
                    FetchPlan = new RuleProviderFetchPlanConfig
                    {
                        VehicleType = "inline",
                        SupportsUpdate = false,
                        UsesRemoteSource = false,
                        UsesInlinePayload = true,
                        UsesFallbackPayload = false,
                        ResolvedPath = string.Empty,
                        SourceUrl = string.Empty,
                        RefreshIntervalSeconds = 0,
                        DownloadProxy = string.Empty,
                        SizeLimit = 0,
                        Lifecycle = new ProviderLifecyclePlanConfig
                        {
                            InitialReadsLocalFileFirst = false,
                            FallbackToRemoteOnInitialFailure = false,
                            WritesCacheOnRemoteUpdate = false,
                            WatchesFileChanges = false,
                            StartsPollingLoop = false,
                            UsesBackoffRetry = false,
                            MinBackoffSeconds = 0,
                            MaxBackoffSeconds = 0,
                        },
                        PathSafety = new PathSafetyPlanConfig
                        {
                            RequiresSafePathCheck = false,
                            RejectsAbsolutePathOutsideSafeRoots = false,
                            HomeRootPlaceholder = "${mihira.home}",
                            AllowedRootPlaceholders = ["${mihira.home}"],
                            OriginalPath = string.Empty,
                            ResolvedPath = string.Empty,
                        },
                    },
                    RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
                },
            },
            SubRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase),
            TopLevelRules = [],
        };

        var runtime = MihomoRuleRuntimeCatalogBuilder.Build(catalog);
        var provider = runtime.Providers.Providers["rp-classical"];

        Assert.Single(provider.ClassicalRuleNodes);
        var node = Assert.IsType<LogicRuleNode>(provider.ClassicalRuleNodes[0]);
        Assert.Equal(RuleKind.And, node.Kind);
        Assert.Equal(2, node.ChildNodes.Count);
    }
}
