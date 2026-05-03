using Mihira.Rules.Models;
using Mihira.Rules.Runtime;

namespace Mihira.IntegrationTests;

public sealed class RuleWrapperStateTests
{
    [Xunit.Fact]
    public void WrapperState_Should_Record_Hit_And_Miss()
    {
        var node = new AtomicRuleNode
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
        };

        var wrapper = new RuleWrapperState(node);
        wrapper.Hit();
        wrapper.Miss();

        Assert.Equal(2, wrapper.EvaluationCount);
        Assert.Equal(1, wrapper.HitCount);
        Assert.Equal(1, wrapper.MissCount);
        Assert.NotNull(wrapper.EvaluatedAt);
        Assert.NotNull(wrapper.HitAt);
        Assert.NotNull(wrapper.MissAt);
    }

    [Xunit.Fact]
    public void WrapperState_Should_Allow_Disable_Toggle()
    {
        var node = new AtomicRuleNode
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
        };

        var wrapper = new RuleWrapperState(node);
        wrapper.SetDisabled(true);
        Assert.True(wrapper.Disabled);
        wrapper.SetDisabled(false);
        Assert.False(wrapper.Disabled);
    }

    [Xunit.Fact]
    public void WrapperCatalog_Should_Wrap_TopLevel_And_SubRules()
    {
        var runtimeCatalog = new RuleRuntimeCatalog
        {
            Providers = new RuleProviderRuntimeCatalog
            {
                Providers = new Dictionary<string, RuleProviderRuntimeNode>(StringComparer.OrdinalIgnoreCase),
            },
            SubRules = new Dictionary<string, IReadOnlyList<RuleNode>>(StringComparer.OrdinalIgnoreCase)
            {
                ["sub-a"] =
                [
                    new AtomicRuleNode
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
                    },
                ],
            },
            TopLevelRules =
            [
                new AtomicRuleNode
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
                },
            ],
        };

        var wrapped = RuleWrapperCatalogBuilder.Build(runtimeCatalog);

        Assert.Single(wrapped.TopLevelRules);
        Assert.Single(wrapped.SubRules["sub-a"]);
        Assert.Equal(RuleWrapperScope.TopLevel, wrapped.TopLevelRules[0].Scope);
        Assert.Equal(0, wrapped.TopLevelRules[0].Order);
        Assert.Equal(RuleWrapperScope.SubRule, wrapped.SubRules["sub-a"][0].Scope);
        Assert.Equal("sub-a", wrapped.SubRules["sub-a"][0].ScopeName);
    }

    [Xunit.Fact]
    public void WrapperState_Should_Record_Last_Decision_Metadata_On_Hit()
    {
        var node = new AtomicRuleNode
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
        };

        var wrapper = new RuleWrapperState(node, RuleWrapperScope.TopLevel, null, 2);
        wrapper.Hit(new Mihira.Rules.Abstractions.RuleDecision(
            "DIRECT",
            "DIRECT",
            null,
            null,
            "trace-123"));

        Assert.Equal(1, wrapper.EvaluationCount);
        Assert.Equal("trace-123", wrapper.LastTraceId);
        Assert.Equal("DIRECT", wrapper.LastSelectedOutboundName);
        Assert.Equal("DIRECT", wrapper.LastPolicyName);
    }
}
