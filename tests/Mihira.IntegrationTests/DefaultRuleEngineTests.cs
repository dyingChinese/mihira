using Mihira.Rules.Abstractions;
using Mihira.Rules.Models;
using Mihira.Rules.Runtime;
using Mihira.Core.Observability;

namespace Mihira.IntegrationTests;

public sealed class DefaultRuleEngineTests
{
    [Xunit.Fact]
    public async Task RuleEngine_Should_Match_Domain_Before_Match()
    {
        var sink = new RecordingEventSink();
        var engine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(new AtomicRuleNode
                    {
                        Kind = RuleKind.Domain,
                        Adapter = "Proxy-A",
                        Payload = "example.com",
                        OriginalText = "DOMAIN,example.com,Proxy-A",
                        Parameters = [],
                        ProviderNames = [],
                        Semantics = new AtomicRuleSemantics
                        {
                            IsSourceScope = false,
                            NoResolveIp = false,
                            RequiresResolveIp = false,
                            RequiresProcessLookup = false,
                            RequiresGeoData = false,
                            RequiresMmdb = false,
                            IsRegexPayload = false,
                            IsWildcardPayload = false,
                            IsRangePayload = false,
                            NormalizedPayload = "example.com",
                            DependencyKeys = [],
                        },
                    }),
                    new RuleWrapperState(new AtomicRuleNode
                    {
                        Kind = RuleKind.Match,
                        Adapter = "DIRECT",
                        Payload = string.Empty,
                        OriginalText = "MATCH,DIRECT",
                        Parameters = [],
                        ProviderNames = [],
                        Semantics = new AtomicRuleSemantics
                        {
                            IsSourceScope = false,
                            NoResolveIp = false,
                            RequiresResolveIp = false,
                            RequiresProcessLookup = false,
                            RequiresGeoData = false,
                            RequiresMmdb = false,
                            IsRegexPayload = false,
                            IsWildcardPayload = false,
                            IsRangePayload = false,
                            NormalizedPayload = string.Empty,
                            DependencyKeys = [],
                        },
                    }),
                ],
            },
            sink);

        var decision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 443,
                Network = "tcp",
                SourceTag = "mixed-main",
            },
            CancellationToken.None);

        Assert.Equal("Proxy-A", decision.PolicyName);
        Assert.Equal("Proxy-A", decision.SelectedOutboundName);
        Assert.Contains(RuntimeEventNames.RuleMatched, sink.EventNames);
    }

    [Xunit.Fact]
    public async Task RuleEngine_Should_Match_Network_And_DstPort()
    {
        var engine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(new NetworkRuleNode
                    {
                        Kind = RuleKind.Network,
                        Adapter = "UDP-Proxy",
                        Payload = "udp",
                        OriginalText = "NETWORK,udp,UDP-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        NormalizedNetwork = "UDP",
                    }),
                    new RuleWrapperState(new RangeRuleNode
                    {
                        Kind = RuleKind.DstPort,
                        Adapter = "HTTPS-Proxy",
                        Payload = "443",
                        OriginalText = "DST-PORT,443,HTTPS-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        Ranges =
                        [
                            new NumericRange { Start = 443, End = 443 },
                        ],
                    }),
                ],
            });

        var decision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.org",
                DestinationPort = 443,
                Network = "tcp",
                SourceTag = "mixed-main",
            },
            CancellationToken.None);

        Assert.Equal("HTTPS-Proxy", decision.SelectedOutboundName);
    }

    [Xunit.Fact]
    public async Task RuleEngine_Should_Evaluate_Logic_And_Or_Not()
    {
        var engine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(new LogicRuleNode
                    {
                        Kind = RuleKind.And,
                        Adapter = "And-Proxy",
                        Payload = "(DOMAIN,example.com),(DST-PORT,443)",
                        OriginalText = "AND,(DOMAIN,example.com),(DST-PORT,443),And-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        Expression = "(DOMAIN,example.com),(DST-PORT,443)",
                        ChildRuleExpressions = ["DOMAIN,example.com", "DST-PORT,443"],
                        ChildNodes =
                        [
                            CreateDomainRule("example.com", string.Empty),
                            CreateDstPortRule(443, string.Empty),
                        ],
                        SubRuleName = null,
                    }),
                ],
            });

        var andDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 443,
                Network = "tcp",
            },
            CancellationToken.None);

        Assert.Equal("And-Proxy", andDecision.SelectedOutboundName);

        var orEngine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(new LogicRuleNode
                    {
                        Kind = RuleKind.Or,
                        Adapter = "Or-Proxy",
                        Payload = "(DOMAIN,nope.example),(DST-PORT,443)",
                        OriginalText = "OR,(DOMAIN,nope.example),(DST-PORT,443),Or-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        Expression = "(DOMAIN,nope.example),(DST-PORT,443)",
                        ChildRuleExpressions = ["DOMAIN,nope.example", "DST-PORT,443"],
                        ChildNodes =
                        [
                            CreateDomainRule("nope.example", string.Empty),
                            CreateDstPortRule(443, string.Empty),
                        ],
                        SubRuleName = null,
                    }),
                ],
            });

        var orDecision = await orEngine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 443,
                Network = "tcp",
            },
            CancellationToken.None);

        Assert.Equal("Or-Proxy", orDecision.SelectedOutboundName);

        var notEngine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(new LogicRuleNode
                    {
                        Kind = RuleKind.Not,
                        Adapter = "Not-Proxy",
                        Payload = "(DOMAIN,blocked.example)",
                        OriginalText = "NOT,(DOMAIN,blocked.example),Not-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        Expression = "(DOMAIN,blocked.example)",
                        ChildRuleExpressions = ["DOMAIN,blocked.example"],
                        ChildNodes =
                        [
                            CreateDomainRule("blocked.example", string.Empty),
                        ],
                        SubRuleName = null,
                    }),
                ],
            });

        var notDecision = await notEngine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 80,
                Network = "tcp",
            },
            CancellationToken.None);

        Assert.Equal("Not-Proxy", notDecision.SelectedOutboundName);
    }

    [Xunit.Fact]
    public async Task RuleEngine_Should_Evaluate_SubRule_And_Return_Inner_Policy()
    {
        var catalog = new RuleWrapperCatalog
        {
            SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase)
            {
                ["sub-a"] =
                [
                    new RuleWrapperState(CreateDomainRule("example.com", "Sub-Proxy"), RuleWrapperScope.SubRule, "sub-a", 0),
                    new RuleWrapperState(CreateMatchRule("DIRECT"), RuleWrapperScope.SubRule, "sub-a", 1),
                ],
            },
            TopLevelRules =
            [
                new RuleWrapperState(new LogicRuleNode
                {
                    Kind = RuleKind.SubRules,
                    Adapter = "sub-a",
                    Payload = "(NETWORK,tcp)",
                    OriginalText = "SUB-RULE,(NETWORK,tcp),sub-a",
                    Parameters = [],
                    ProviderNames = [],
                    Expression = "(NETWORK,tcp)",
                    ChildRuleExpressions = ["NETWORK,tcp"],
                    ChildNodes =
                    [
                        new NetworkRuleNode
                        {
                            Kind = RuleKind.Network,
                            Adapter = string.Empty,
                            Payload = "tcp",
                            OriginalText = "NETWORK,tcp",
                            Parameters = [],
                            ProviderNames = [],
                            NormalizedNetwork = "TCP",
                        },
                    ],
                    SubRuleName = "sub-a",
                }, RuleWrapperScope.TopLevel, null, 0),
            ],
        };
        var engine = new DefaultRuleEngine(catalog);

        var decision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 80,
                Network = "tcp",
            },
            CancellationToken.None);

        Assert.Equal("Sub-Proxy", decision.SelectedOutboundName);
        Assert.Equal(1, catalog.TopLevelRules[0].HitCount);
        Assert.Equal("Sub-Proxy", catalog.TopLevelRules[0].LastSelectedOutboundName);
        Assert.Equal("Sub-Proxy", catalog.SubRules["sub-a"][0].LastSelectedOutboundName);
    }

    [Xunit.Fact]
    public async Task RuleEngine_Should_Evaluate_RuleSet_Domain_And_Classical()
    {
        var engine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(new RuleSetReferenceNode
                    {
                        Kind = RuleKind.RuleSet,
                        Adapter = "Domain-Set",
                        Payload = "rp-domain",
                        OriginalText = "RULE-SET,rp-domain,Domain-Set",
                        Parameters = [],
                        ProviderNames = ["rp-domain"],
                        RuleProviderName = "rp-domain",
                        IsSourceMode = false,
                        NoResolveIp = false,
                        Provider = new RuleProviderRuntimeNode
                        {
                            Name = "rp-domain",
                            Behavior = "domain",
                            Format = "yaml",
                            InlinePayload = ["example.com", "cdn.example.net"],
                            DomainEntries = ["example.com", "cdn.example.net"],
                            StrategyPlan = new RuleProviderStrategyPlan
                            {
                                Kind = RuleProviderStrategyKind.Domain,
                                SupportsMrs = true,
                                UsesParseRuleCallback = false,
                                IsInlineBootstrapped = true,
                                UnsupportedRuleKinds = [],
                            },
                            BindingPlan = new RuleProviderBindingPlan
                            {
                                RequiresRuleUpdateCallback = false,
                                SupportsFetcherLifecycle = false,
                                SupportsInlineLifecycle = true,
                                RebuildsStrategyOnUpdate = false,
                            },
                        },
                    }),
                    new RuleWrapperState(new RuleSetReferenceNode
                    {
                        Kind = RuleKind.RuleSet,
                        Adapter = "Classical-Set",
                        Payload = "rp-classical",
                        OriginalText = "RULE-SET,rp-classical,Classical-Set",
                        Parameters = [],
                        ProviderNames = ["rp-classical"],
                        RuleProviderName = "rp-classical",
                        IsSourceMode = false,
                        NoResolveIp = false,
                        Provider = new RuleProviderRuntimeNode
                        {
                            Name = "rp-classical",
                            Behavior = "classical",
                            Format = "yaml",
                            InlinePayload = ["DOMAIN-SUFFIX,example.org,DIRECT", "DST-PORT,8443,DIRECT"],
                            ClassicalRuleNodes =
                            [
                                new AtomicRuleNode
                                {
                                    Kind = RuleKind.DomainSuffix,
                                    Adapter = "DIRECT",
                                    Payload = "example.org",
                                    OriginalText = "DOMAIN-SUFFIX,example.org,DIRECT",
                                    Parameters = [],
                                    ProviderNames = [],
                                    Semantics = CreateSemantics("example.org"),
                                },
                                new RangeRuleNode
                                {
                                    Kind = RuleKind.DstPort,
                                    Adapter = "DIRECT",
                                    Payload = "8443",
                                    OriginalText = "DST-PORT,8443,DIRECT",
                                    Parameters = [],
                                    ProviderNames = [],
                                    Ranges = [new NumericRange { Start = 8443, End = 8443 }],
                                },
                            ],
                            StrategyPlan = new RuleProviderStrategyPlan
                            {
                                Kind = RuleProviderStrategyKind.Classical,
                                SupportsMrs = false,
                                UsesParseRuleCallback = true,
                                IsInlineBootstrapped = true,
                                UnsupportedRuleKinds = [RuleKind.Match, RuleKind.RuleSet, RuleKind.SubRules],
                            },
                            BindingPlan = new RuleProviderBindingPlan
                            {
                                RequiresRuleUpdateCallback = false,
                                SupportsFetcherLifecycle = false,
                                SupportsInlineLifecycle = true,
                                RebuildsStrategyOnUpdate = false,
                            },
                        },
                    }),
                ],
            });

        var domainDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "api.example.com",
                DestinationPort = 443,
                Network = "tcp",
            },
            CancellationToken.None);

        Assert.Equal("Domain-Set", domainDecision.SelectedOutboundName);

        var classicalDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "files.example.org",
                DestinationPort = 80,
                Network = "tcp",
            },
            CancellationToken.None);

        Assert.Equal("Classical-Set", classicalDecision.SelectedOutboundName);
    }

    [Xunit.Fact]
    public async Task RuleEngine_Should_Evaluate_Common_Domain_Variants_And_IpCidr()
    {
        var engine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(new AtomicRuleNode
                    {
                        Kind = RuleKind.DomainKeyword,
                        Adapter = "Keyword-Proxy",
                        Payload = "google",
                        OriginalText = "DOMAIN-KEYWORD,google,Keyword-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        Semantics = CreateSemantics("google"),
                    }),
                    new RuleWrapperState(new AtomicRuleNode
                    {
                        Kind = RuleKind.DomainRegex,
                        Adapter = "Regex-Proxy",
                        Payload = @"^api\d+\.example\.com$",
                        OriginalText = @"DOMAIN-REGEX,^api\d+\.example\.com$,Regex-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        Semantics = CreateSemantics(@"^api\d+\.example\.com$"),
                    }),
                    new RuleWrapperState(new AtomicRuleNode
                    {
                        Kind = RuleKind.DomainWildcard,
                        Adapter = "Wildcard-Proxy",
                        Payload = "*.assets.example.com",
                        OriginalText = "DOMAIN-WILDCARD,*.assets.example.com,Wildcard-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        Semantics = CreateSemantics("*.assets.example.com"),
                    }),
                    new RuleWrapperState(new AddressRuleNode
                    {
                        Kind = RuleKind.IpCidr,
                        Adapter = "IpCidr-Proxy",
                        Payload = "10.0.0.0/8",
                        OriginalText = "IP-CIDR,10.0.0.0/8,IpCidr-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        IsSourceScope = false,
                        NoResolveIp = false,
                        RequiresGeoData = false,
                        RequiresMmdb = false,
                        NormalizedPayload = "10.0.0.0/8",
                    }),
                ],
            });

        var keywordDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "www.googlevideo.com",
                DestinationPort = 443,
                Network = "tcp",
            },
            CancellationToken.None);
        Assert.Equal("Keyword-Proxy", keywordDecision.SelectedOutboundName);

        var regexDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "api12.example.com",
                DestinationPort = 443,
                Network = "tcp",
            },
            CancellationToken.None);
        Assert.Equal("Regex-Proxy", regexDecision.SelectedOutboundName);

        var wildcardDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "cdn.assets.example.com",
                DestinationPort = 443,
                Network = "tcp",
            },
            CancellationToken.None);
        Assert.Equal("Wildcard-Proxy", wildcardDecision.SelectedOutboundName);

        var ipCidrDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "10.1.2.3",
                DestinationIp = "10.1.2.3",
                DestinationPort = 443,
                Network = "tcp",
            },
            CancellationToken.None);
        Assert.Equal("IpCidr-Proxy", ipCidrDecision.SelectedOutboundName);
    }

    [Xunit.Fact]
    public async Task RuleEngine_Should_Evaluate_RuleSet_IpCidr()
    {
        var engine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(new RuleSetReferenceNode
                    {
                        Kind = RuleKind.RuleSet,
                        Adapter = "IpSet-Proxy",
                        Payload = "rp-ip",
                        OriginalText = "RULE-SET,rp-ip,IpSet-Proxy",
                        Parameters = [],
                        ProviderNames = ["rp-ip"],
                        RuleProviderName = "rp-ip",
                        IsSourceMode = false,
                        NoResolveIp = false,
                        Provider = new RuleProviderRuntimeNode
                        {
                            Name = "rp-ip",
                            Behavior = "ipcidr",
                            Format = "yaml",
                            InlinePayload = ["10.0.0.0/8", "192.168.0.0/16"],
                            IpCidrEntries = ["10.0.0.0/8", "192.168.0.0/16"],
                            StrategyPlan = new RuleProviderStrategyPlan
                            {
                                Kind = RuleProviderStrategyKind.IpCidr,
                                SupportsMrs = true,
                                UsesParseRuleCallback = false,
                                IsInlineBootstrapped = true,
                                UnsupportedRuleKinds = [],
                            },
                            BindingPlan = new RuleProviderBindingPlan
                            {
                                RequiresRuleUpdateCallback = false,
                                SupportsFetcherLifecycle = false,
                                SupportsInlineLifecycle = true,
                                RebuildsStrategyOnUpdate = false,
                            },
                        },
                    }),
                ],
            });

        var decision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "192.168.1.10",
                DestinationIp = "192.168.1.10",
                DestinationPort = 53,
                Network = "udp",
            },
            CancellationToken.None);

        Assert.Equal("IpSet-Proxy", decision.SelectedOutboundName);
    }

    [Xunit.Fact]
    public async Task RuleEngine_Should_Evaluate_RuleSet_IpCidr_In_Source_Mode()
    {
        var engine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(new RuleSetReferenceNode
                    {
                        Kind = RuleKind.RuleSet,
                        Adapter = "Src-IpSet-Proxy",
                        Payload = "rp-src-ip",
                        OriginalText = "RULE-SET,rp-src-ip,Src-IpSet-Proxy,src",
                        Parameters = ["src"],
                        ProviderNames = ["rp-src-ip"],
                        RuleProviderName = "rp-src-ip",
                        IsSourceMode = true,
                        NoResolveIp = true,
                        Provider = new RuleProviderRuntimeNode
                        {
                            Name = "rp-src-ip",
                            Behavior = "ipcidr",
                            Format = "yaml",
                            InlinePayload = ["10.0.0.0/8"],
                            IpCidrEntries = ["10.0.0.0/8"],
                            StrategyPlan = new RuleProviderStrategyPlan
                            {
                                Kind = RuleProviderStrategyKind.IpCidr,
                                SupportsMrs = true,
                                UsesParseRuleCallback = false,
                                IsInlineBootstrapped = true,
                                UnsupportedRuleKinds = [],
                            },
                            BindingPlan = new RuleProviderBindingPlan
                            {
                                RequiresRuleUpdateCallback = false,
                                SupportsFetcherLifecycle = false,
                                SupportsInlineLifecycle = true,
                                RebuildsStrategyOnUpdate = false,
                            },
                        },
                    }),
                ],
            });

        var decision = await engine.EvaluateAsync(
            new RuleInput
            {
                SourceIp = "10.1.2.3",
                DestinationHost = "198.51.100.10",
                DestinationIp = "198.51.100.10",
                DestinationPort = 443,
                Network = "tcp",
            },
            CancellationToken.None);

        Assert.Equal("Src-IpSet-Proxy", decision.SelectedOutboundName);
    }

    [Xunit.Fact]
    public async Task RuleEngine_Should_Evaluate_IpCidr6()
    {
        var engine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(new AddressRuleNode
                    {
                        Kind = RuleKind.IpCidr,
                        Adapter = "IPv6-Proxy",
                        Payload = "2001:db8::/32",
                        OriginalText = "IP-CIDR6,2001:db8::/32,IPv6-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        IsSourceScope = false,
                        NoResolveIp = false,
                        RequiresGeoData = false,
                        RequiresMmdb = false,
                        NormalizedPayload = "2001:db8::/32",
                    }),
                ],
            });

        var decision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "2001:db8::1",
                DestinationIp = "2001:db8::1",
                DestinationPort = 443,
                Network = "tcp",
            },
            CancellationToken.None);

        Assert.Equal("IPv6-Proxy", decision.SelectedOutboundName);
    }

    [Xunit.Fact]
    public async Task RuleEngine_Should_Evaluate_RuleSet_Classical_Logic_Nodes()
    {
        var engine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(new RuleSetReferenceNode
                    {
                        Kind = RuleKind.RuleSet,
                        Adapter = "Classical-Logic-Set",
                        Payload = "rp-classical-logic",
                        OriginalText = "RULE-SET,rp-classical-logic,Classical-Logic-Set",
                        Parameters = [],
                        ProviderNames = ["rp-classical-logic"],
                        RuleProviderName = "rp-classical-logic",
                        IsSourceMode = false,
                        NoResolveIp = false,
                        Provider = new RuleProviderRuntimeNode
                        {
                            Name = "rp-classical-logic",
                            Behavior = "classical",
                            Format = "yaml",
                            InlinePayload = ["AND,(DOMAIN-SUFFIX,example.org),(DST-PORT,8443),DIRECT"],
                            ClassicalRuleNodes =
                            [
                                new LogicRuleNode
                                {
                                    Kind = RuleKind.And,
                                    Adapter = "DIRECT",
                                    Payload = "(DOMAIN-SUFFIX,example.org),(DST-PORT,8443)",
                                    OriginalText = "AND,(DOMAIN-SUFFIX,example.org),(DST-PORT,8443),DIRECT",
                                    Parameters = [],
                                    ProviderNames = [],
                                    Expression = "(DOMAIN-SUFFIX,example.org),(DST-PORT,8443)",
                                    ChildRuleExpressions = ["DOMAIN-SUFFIX,example.org", "DST-PORT,8443"],
                                    ChildNodes =
                                    [
                                        new AtomicRuleNode
                                        {
                                            Kind = RuleKind.DomainSuffix,
                                            Adapter = string.Empty,
                                            Payload = "example.org",
                                            OriginalText = "DOMAIN-SUFFIX,example.org",
                                            Parameters = [],
                                            ProviderNames = [],
                                            Semantics = CreateSemantics("example.org"),
                                        },
                                        new RangeRuleNode
                                        {
                                            Kind = RuleKind.DstPort,
                                            Adapter = string.Empty,
                                            Payload = "8443",
                                            OriginalText = "DST-PORT,8443",
                                            Parameters = [],
                                            ProviderNames = [],
                                            Ranges = [new NumericRange { Start = 8443, End = 8443 }],
                                        },
                                    ],
                                    SubRuleName = null,
                                },
                            ],
                            StrategyPlan = new RuleProviderStrategyPlan
                            {
                                Kind = RuleProviderStrategyKind.Classical,
                                SupportsMrs = false,
                                UsesParseRuleCallback = true,
                                IsInlineBootstrapped = true,
                                UnsupportedRuleKinds = [RuleKind.Match, RuleKind.RuleSet, RuleKind.SubRules],
                            },
                            BindingPlan = new RuleProviderBindingPlan
                            {
                                RequiresRuleUpdateCallback = false,
                                SupportsFetcherLifecycle = false,
                                SupportsInlineLifecycle = true,
                                RebuildsStrategyOnUpdate = false,
                            },
                        },
                    }),
                ],
            });

        var decision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "files.example.org",
                DestinationPort = 8443,
                Network = "tcp",
            },
            CancellationToken.None);

        Assert.Equal("Classical-Logic-Set", decision.SelectedOutboundName);
    }

    [Xunit.Fact]
    public async Task RuleEngine_Should_Evaluate_Process_Rules()
    {
        var engine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(CreateProcessRule(RuleKind.ProcessNameRegex, "^chrome.*", "Process-Regex", isRegex: true, isWildcard: false)),
                    new RuleWrapperState(CreateProcessRule(RuleKind.ProcessPathWildcard, @"C:\Program Files\*\app.exe", "Process-Wildcard", isRegex: false, isWildcard: true)),
                ],
            });

        var regexDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 443,
                Network = "tcp",
                ProcessName = "chrome.exe",
            },
            CancellationToken.None);
        Assert.Equal("Process-Regex", regexDecision.SelectedOutboundName);

        var wildcardDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 443,
                Network = "tcp",
                ProcessPath = @"C:\Program Files\Vendor\app.exe",
            },
            CancellationToken.None);
        Assert.Equal("Process-Wildcard", wildcardDecision.SelectedOutboundName);
    }

    [Xunit.Fact]
    public async Task RuleEngine_Should_Evaluate_Inbound_And_GeoIp_Rules()
    {
        var engine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(CreateInboundRule(RuleKind.InName, "mixed-main/http-in", ["mixed-main", "http-in"], "Inbound-Name")),
                    new RuleWrapperState(CreateInboundRule(RuleKind.InType, "socks/http", ["SOCKS", "HTTP"], "Inbound-Type")),
                    new RuleWrapperState(CreateInboundRule(RuleKind.InUser, "alice/bob", ["alice", "bob"], "Inbound-User")),
                    new RuleWrapperState(new RangeRuleNode
                    {
                        Kind = RuleKind.InPort,
                        Adapter = "Inbound-Port",
                        Payload = "7890",
                        OriginalText = "IN-PORT,7890,Inbound-Port",
                        Parameters = [],
                        ProviderNames = [],
                        Ranges =
                        [
                            new NumericRange { Start = 7890, End = 7890 },
                        ],
                    }),
                    new RuleWrapperState(new AddressRuleNode
                    {
                        Kind = RuleKind.GeoIp,
                        Adapter = "Geo-Proxy",
                        Payload = "CN",
                        OriginalText = "GEOIP,CN,Geo-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        IsSourceScope = false,
                        NoResolveIp = false,
                        RequiresGeoData = true,
                        RequiresMmdb = false,
                        NormalizedPayload = "CN",
                    }),
                ],
            });

        var inNameDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 80,
                Network = "tcp",
                InboundName = "http-in",
            },
            CancellationToken.None);
        Assert.Equal("Inbound-Name", inNameDecision.SelectedOutboundName);

        var inTypeDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 80,
                Network = "tcp",
                InboundType = "http",
            },
            CancellationToken.None);
        Assert.Equal("Inbound-Type", inTypeDecision.SelectedOutboundName);

        var inUserDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 80,
                Network = "tcp",
                InboundUser = "bob",
            },
            CancellationToken.None);
        Assert.Equal("Inbound-User", inUserDecision.SelectedOutboundName);

        var inPortDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 80,
                Network = "tcp",
                InboundPort = 7890,
            },
            CancellationToken.None);
        Assert.Equal("Inbound-Port", inPortDecision.SelectedOutboundName);

        var geoDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "1.1.1.1",
                DestinationIp = "1.1.1.1",
                DestinationCountryCode = "CN",
                DestinationPort = 53,
                Network = "udp",
            },
            CancellationToken.None);
        Assert.Equal("Geo-Proxy", geoDecision.SelectedOutboundName);
    }

    [Xunit.Fact]
    public async Task RuleEngine_Should_Evaluate_GeoSite_Asn_Src_And_Range_Rules()
    {
        var engine = new DefaultRuleEngine(
            new RuleWrapperCatalog
            {
                SubRules = new Dictionary<string, IReadOnlyList<RuleWrapperState>>(StringComparer.OrdinalIgnoreCase),
                TopLevelRules =
                [
                    new RuleWrapperState(new AddressRuleNode
                    {
                        Kind = RuleKind.GeoSite,
                        Adapter = "GeoSite-Proxy",
                        Payload = "geolocation-!cn",
                        OriginalText = "GEOSITE,geolocation-!cn,GeoSite-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        IsSourceScope = false,
                        NoResolveIp = false,
                        RequiresGeoData = true,
                        RequiresMmdb = false,
                        NormalizedPayload = "geolocation-!cn",
                    }),
                    new RuleWrapperState(new AddressRuleNode
                    {
                        Kind = RuleKind.IpAsn,
                        Adapter = "Dst-Asn-Proxy",
                        Payload = "15169",
                        OriginalText = "IP-ASN,15169,Dst-Asn-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        IsSourceScope = false,
                        NoResolveIp = false,
                        RequiresGeoData = false,
                        RequiresMmdb = false,
                        NormalizedPayload = "15169",
                    }),
                    new RuleWrapperState(new AddressRuleNode
                    {
                        Kind = RuleKind.SrcIpAsn,
                        Adapter = "Src-Asn-Proxy",
                        Payload = "64512",
                        OriginalText = "SRC-IP-ASN,64512,Src-Asn-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        IsSourceScope = true,
                        NoResolveIp = true,
                        RequiresGeoData = false,
                        RequiresMmdb = false,
                        NormalizedPayload = "64512",
                    }),
                    new RuleWrapperState(new AddressRuleNode
                    {
                        Kind = RuleKind.SrcIpCidr,
                        Adapter = "Src-Cidr-Proxy",
                        Payload = "172.16.0.0/12",
                        OriginalText = "SRC-IP-CIDR,172.16.0.0/12,Src-Cidr-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        IsSourceScope = true,
                        NoResolveIp = true,
                        RequiresGeoData = false,
                        RequiresMmdb = false,
                        NormalizedPayload = "172.16.0.0/12",
                    }),
                    new RuleWrapperState(new AddressRuleNode
                    {
                        Kind = RuleKind.SrcIpSuffix,
                        Adapter = "Src-Suffix-Proxy",
                        Payload = ".42",
                        OriginalText = "SRC-IP-SUFFIX,.42,Src-Suffix-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        IsSourceScope = true,
                        NoResolveIp = true,
                        RequiresGeoData = false,
                        RequiresMmdb = false,
                        NormalizedPayload = ".42",
                    }),
                    new RuleWrapperState(new AddressRuleNode
                    {
                        Kind = RuleKind.SrcGeoIp,
                        Adapter = "Src-Geo-Proxy",
                        Payload = "US",
                        OriginalText = "SRC-GEOIP,US,Src-Geo-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        IsSourceScope = true,
                        NoResolveIp = true,
                        RequiresGeoData = true,
                        RequiresMmdb = false,
                        NormalizedPayload = "US",
                    }),
                    new RuleWrapperState(new RangeRuleNode
                    {
                        Kind = RuleKind.SrcPort,
                        Adapter = "Src-Port-Proxy",
                        Payload = "12345",
                        OriginalText = "SRC-PORT,12345,Src-Port-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        Ranges = [new NumericRange { Start = 12345, End = 12345 }],
                    }),
                    new RuleWrapperState(new RangeRuleNode
                    {
                        Kind = RuleKind.Uid,
                        Adapter = "Uid-Proxy",
                        Payload = "1000",
                        OriginalText = "UID,1000,Uid-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        Ranges = [new NumericRange { Start = 1000, End = 1000 }],
                    }),
                    new RuleWrapperState(new RangeRuleNode
                    {
                        Kind = RuleKind.Dscp,
                        Adapter = "Dscp-Proxy",
                        Payload = "46",
                        OriginalText = "DSCP,46,Dscp-Proxy",
                        Parameters = [],
                        ProviderNames = [],
                        Ranges = [new NumericRange { Start = 46, End = 46 }],
                    }),
                ],
            });

        var geoSiteDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "video.example",
                DestinationGeoSiteTags = ["geolocation-!cn", "streaming"],
                DestinationPort = 443,
                Network = "tcp",
            },
            CancellationToken.None);
        Assert.Equal("GeoSite-Proxy", geoSiteDecision.SelectedOutboundName);

        var dstAsnDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "8.8.8.8",
                DestinationIp = "8.8.8.8",
                DestinationAsn = 15169,
                DestinationPort = 53,
                Network = "udp",
            },
            CancellationToken.None);
        Assert.Equal("Dst-Asn-Proxy", dstAsnDecision.SelectedOutboundName);

        var srcAsnDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 443,
                Network = "tcp",
                SourceAsn = 64512,
            },
            CancellationToken.None);
        Assert.Equal("Src-Asn-Proxy", srcAsnDecision.SelectedOutboundName);

        var srcCidrDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                SourceIp = "172.16.5.10",
                DestinationHost = "example.com",
                DestinationPort = 443,
                Network = "tcp",
            },
            CancellationToken.None);
        Assert.Equal("Src-Cidr-Proxy", srcCidrDecision.SelectedOutboundName);

        var srcSuffixDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                SourceIp = "10.0.0.42",
                DestinationHost = "example.com",
                DestinationPort = 443,
                Network = "tcp",
            },
            CancellationToken.None);
        Assert.Equal("Src-Suffix-Proxy", srcSuffixDecision.SelectedOutboundName);

        var srcGeoDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 443,
                Network = "tcp",
                SourceCountryCode = "US",
            },
            CancellationToken.None);
        Assert.Equal("Src-Geo-Proxy", srcGeoDecision.SelectedOutboundName);

        var srcPortDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 443,
                Network = "tcp",
                SourcePort = 12345,
            },
            CancellationToken.None);
        Assert.Equal("Src-Port-Proxy", srcPortDecision.SelectedOutboundName);

        var uidDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 443,
                Network = "tcp",
                UserId = 1000,
            },
            CancellationToken.None);
        Assert.Equal("Uid-Proxy", uidDecision.SelectedOutboundName);

        var dscpDecision = await engine.EvaluateAsync(
            new RuleInput
            {
                DestinationHost = "example.com",
                DestinationPort = 443,
                Network = "tcp",
                Dscp = 46,
            },
            CancellationToken.None);
        Assert.Equal("Dscp-Proxy", dscpDecision.SelectedOutboundName);
    }

    private static AtomicRuleSemantics CreateSemantics(string payload)
        => new()
        {
            IsSourceScope = false,
            NoResolveIp = false,
            RequiresResolveIp = false,
            RequiresProcessLookup = false,
            RequiresGeoData = false,
            RequiresMmdb = false,
            IsRegexPayload = false,
            IsWildcardPayload = false,
            IsRangePayload = false,
            NormalizedPayload = payload,
            DependencyKeys = [],
        };

    private static ProcessRuleNode CreateProcessRule(RuleKind kind, string payload, string adapter, bool isRegex, bool isWildcard)
        => new()
        {
            Kind = kind,
            Adapter = adapter,
            Payload = payload,
            OriginalText = $"{kind},{payload},{adapter}",
            Parameters = [],
            ProviderNames = [],
            RequiresProcessLookup = true,
            IsRegex = isRegex,
            IsWildcard = isWildcard,
        };

    private static InboundRuleNode CreateInboundRule(RuleKind kind, string payload, IReadOnlyList<string> values, string adapter)
        => new()
        {
            Kind = kind,
            Adapter = adapter,
            Payload = payload,
            OriginalText = $"{kind},{payload},{adapter}",
            Parameters = [],
            ProviderNames = [],
            Values = values,
            NormalizedPayload = payload,
        };

    private static AtomicRuleNode CreateDomainRule(string host, string adapter)
        => new()
        {
            Kind = RuleKind.Domain,
            Adapter = adapter,
            Payload = host,
            OriginalText = $"DOMAIN,{host},{adapter}",
            Parameters = [],
            ProviderNames = [],
            Semantics = CreateSemantics(host),
        };

    private static AtomicRuleNode CreateMatchRule(string adapter)
        => new()
        {
            Kind = RuleKind.Match,
            Adapter = adapter,
            Payload = string.Empty,
            OriginalText = $"MATCH,{adapter}",
            Parameters = [],
            ProviderNames = [],
            Semantics = CreateSemantics(string.Empty),
        };

    private static RangeRuleNode CreateDstPortRule(ulong port, string adapter)
        => new()
        {
            Kind = RuleKind.DstPort,
            Adapter = adapter,
            Payload = port.ToString(),
            OriginalText = $"DST-PORT,{port},{adapter}",
            Parameters = [],
            ProviderNames = [],
            Ranges =
            [
                new NumericRange { Start = port, End = port },
            ],
        };

    private sealed class RecordingEventSink : IRuntimeEventSink
    {
        private readonly List<RuntimeEvent> _events = [];

        public IReadOnlyList<string> EventNames => _events.Select(e => e.Name).ToList();

        public void Publish(RuntimeEvent runtimeEvent)
        {
            _events.Add(runtimeEvent);
        }
    }
}
