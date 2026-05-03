using Mihira.Rules.Abstractions;
using Mihira.Rules.Models;
using Mihira.Core.Observability;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace Mihira.Rules.Runtime;

/// <summary>
/// 最小真实规则执行器。
/// <para>
/// 当前阶段支持常见原子规则、逻辑规则、`SUB-RULE` 与 `RULE-SET` 的最小执行路径。
/// </para>
/// </summary>
public sealed class DefaultRuleEngine : IRuleEngine
{
    private readonly RuleWrapperCatalog _catalog;
    private readonly IRuntimeEventSink _eventSink;

    public DefaultRuleEngine(RuleWrapperCatalog catalog, IRuntimeEventSink? eventSink = null)
    {
        _catalog = catalog;
        _eventSink = eventSink ?? NullRuntimeEventSink.Instance;
    }

    public ValueTask<RuleDecision> EvaluateAsync(RuleInput input, CancellationToken cancellationToken)
    {
        if (TryEvaluateWrappers(_catalog.TopLevelRules, input, out var decision))
        {
            _eventSink.Publish(new RuntimeEvent
            {
                Name = RuntimeEventNames.RuleMatched,
                TraceId = decision.TraceId,
                Attributes = decision.Attributes,
            });
            return ValueTask.FromResult(decision);
        }

        throw new InvalidOperationException("No rule matched the current input");
    }

    private bool TryEvaluateWrappers(
        IReadOnlyList<RuleWrapperState> wrappers,
        RuleInput input,
        out RuleDecision decision)
    {
        foreach (var wrapper in wrappers)
        {
            if (wrapper.Disabled)
            {
                continue;
            }

            if (TryEvaluateRule(wrapper.Rule, input, out decision))
            {
                wrapper.Hit(decision);
                return true;
            }

            wrapper.Miss();
        }

        decision = default!;
        return false;
    }

    private bool TryEvaluateRule(RuleNode rule, RuleInput input, out RuleDecision decision)
    {
        if (rule is LogicRuleNode logic)
        {
            return TryEvaluateLogicRule(logic, input, out decision);
        }

        if (rule is RuleSetReferenceNode ruleSet)
        {
            if (IsRuleSetMatch(ruleSet, input))
            {
                decision = CreateDecision(rule.Adapter, rule, input);
                return true;
            }

            decision = default!;
            return false;
        }

        if (IsAtomicMatch(rule, input))
        {
            decision = CreateDecision(rule.Adapter, rule, input);
            return true;
        }

        decision = default!;
        return false;
    }

    private bool TryEvaluateLogicRule(LogicRuleNode logic, RuleInput input, out RuleDecision decision)
    {
        switch (logic.Kind)
        {
            case RuleKind.And:
                if (logic.ChildNodes.All(child => IsRuleMatched(child, input)))
                {
                    decision = CreateDecision(logic.Adapter, logic, input);
                    return true;
                }
                break;
            case RuleKind.Or:
                if (logic.ChildNodes.Any(child => IsRuleMatched(child, input)))
                {
                    decision = CreateDecision(logic.Adapter, logic, input);
                    return true;
                }
                break;
            case RuleKind.Not:
                if (logic.ChildNodes.Count == 1 && !IsRuleMatched(logic.ChildNodes[0], input))
                {
                    decision = CreateDecision(logic.Adapter, logic, input);
                    return true;
                }
                break;
            case RuleKind.SubRules:
                if (logic.ChildNodes.Count == 1
                    && IsRuleMatched(logic.ChildNodes[0], input)
                    && !string.IsNullOrWhiteSpace(logic.SubRuleName)
                    && _catalog.SubRules.TryGetValue(logic.SubRuleName, out var subRules)
                    && TryEvaluateWrappers(subRules, input, out decision))
                {
                    return true;
                }
                break;
        }

        decision = default!;
        return false;
    }

    private bool IsRuleMatched(RuleNode rule, RuleInput input)
        => TryEvaluateRule(rule, input, out _);

    private static RuleDecision CreateDecision(string adapter, RuleNode rule, RuleInput? input = null)
        => new(
            adapter,
            adapter,
            null,
            MergeAttributes(
                input?.Attributes,
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    [RuntimeEventAttributeKeys.RuleKind] = rule.Kind.ToString(),
                    [RuntimeEventAttributeKeys.OriginalText] = rule.OriginalText,
                    [RuntimeEventAttributeKeys.SelectedOutboundName] = adapter,
                }),
            input?.TraceId ?? Guid.NewGuid().ToString("n"));

    private static bool IsAtomicMatch(RuleNode rule, RuleInput input)
        => rule switch
        {
            AtomicRuleNode atomic when atomic.Kind == RuleKind.Match => true,
            AtomicRuleNode atomic when atomic.Kind == RuleKind.Domain
                => IsDomainExactMatch(input.DestinationHost, atomic.Payload),
            AtomicRuleNode atomic when atomic.Kind == RuleKind.DomainSuffix
                => IsDomainSuffixMatch(input.DestinationHost, atomic.Payload),
            AtomicRuleNode atomic when atomic.Kind == RuleKind.DomainKeyword
                => NormalizeHost(input.DestinationHost).Contains(NormalizeHost(atomic.Payload), StringComparison.OrdinalIgnoreCase),
            AtomicRuleNode atomic when atomic.Kind == RuleKind.DomainRegex
                => IsRegexMatch(input.DestinationHost, atomic.Payload),
            AtomicRuleNode atomic when atomic.Kind == RuleKind.DomainWildcard
                => IsWildcardMatch(input.DestinationHost, atomic.Payload),
            AddressRuleNode address when address.Kind == RuleKind.GeoSite
                => IsGeoSiteMatch(input, address.NormalizedPayload),
            AddressRuleNode address when address.Kind == RuleKind.IpCidr
                => IsIpCidrMatch(input, address.NormalizedPayload),
            AddressRuleNode address when address.Kind == RuleKind.SrcIpCidr
                => IsIpCidrMatch(input, address.NormalizedPayload, sourceScope: true),
            AddressRuleNode address when address.Kind == RuleKind.IpSuffix
                => IsIpSuffixMatch(input, address.NormalizedPayload),
            AddressRuleNode address when address.Kind == RuleKind.SrcIpSuffix
                => IsIpSuffixMatch(input, address.NormalizedPayload, sourceScope: true),
            AddressRuleNode address when address.Kind == RuleKind.GeoIp
                => IsGeoIpMatch(input, address.NormalizedPayload),
            AddressRuleNode address when address.Kind == RuleKind.SrcGeoIp
                => IsGeoIpMatch(input, address.NormalizedPayload, sourceScope: true),
            AddressRuleNode address when address.Kind == RuleKind.IpAsn
                => IsAsnMatch(input.DestinationAsn, address.NormalizedPayload),
            AddressRuleNode address when address.Kind == RuleKind.SrcIpAsn
                => IsAsnMatch(input.SourceAsn, address.NormalizedPayload),
            RangeRuleNode range when range.Kind == RuleKind.DstPort
                => range.Ranges.Any(r => (ulong)input.DestinationPort >= r.Start && (ulong)input.DestinationPort <= r.End),
            RangeRuleNode range when range.Kind == RuleKind.SrcPort
                => input.SourcePort.HasValue && range.Ranges.Any(r => (ulong)input.SourcePort.Value >= r.Start && (ulong)input.SourcePort.Value <= r.End),
            RangeRuleNode range when range.Kind == RuleKind.InPort
                => input.InboundPort.HasValue && range.Ranges.Any(r => (ulong)input.InboundPort.Value >= r.Start && (ulong)input.InboundPort.Value <= r.End),
            RangeRuleNode range when range.Kind == RuleKind.Dscp
                => input.Dscp.HasValue && range.Ranges.Any(r => input.Dscp.Value >= r.Start && input.Dscp.Value <= r.End),
            RangeRuleNode range when range.Kind == RuleKind.Uid
                => input.UserId.HasValue && range.Ranges.Any(r => input.UserId.Value >= r.Start && input.UserId.Value <= r.End),
            NetworkRuleNode network when network.Kind == RuleKind.Network
                => string.Equals(input.Network, network.NormalizedNetwork, StringComparison.OrdinalIgnoreCase),
            ProcessRuleNode process => IsProcessMatch(process, input),
            InboundRuleNode inbound => IsInboundMatch(inbound, input),
            _ => false,
        };

    private static bool IsRuleSetMatch(RuleSetReferenceNode ruleSet, RuleInput input)
    {
        var provider = ruleSet.Provider;
        if (provider is null)
        {
            return false;
        }

        return provider.StrategyPlan.Kind switch
        {
            RuleProviderStrategyKind.Domain => provider.DomainEntries.Any(entry => IsDomainEntryMatch(input.DestinationHost, entry)),
            RuleProviderStrategyKind.Classical => provider.ClassicalRuleNodes.Any(entry => IsRuleMatched(entry, input)),
            RuleProviderStrategyKind.IpCidr => provider.IpCidrEntries.Any(entry => IsIpCidrMatch(input, entry, sourceScope: ruleSet.IsSourceMode)),
            _ => false,
        };
    }

    private static bool IsDomainEntryMatch(string host, string entry)
        => IsDomainExactMatch(host, entry) || IsDomainSuffixMatch(host, entry);

    private static bool IsDomainExactMatch(string host, string payload)
        => string.Equals(NormalizeHost(host), NormalizeHost(payload), StringComparison.OrdinalIgnoreCase);

    private static bool IsDomainSuffixMatch(string host, string payload)
    {
        var normalizedHost = NormalizeHost(host);
        var normalizedPayload = NormalizeHost(payload);
        return string.Equals(normalizedHost, normalizedPayload, StringComparison.OrdinalIgnoreCase)
            || normalizedHost.EndsWith("." + normalizedPayload, StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeHost(string host)
        => host.Trim().Trim('.');

    private static bool IsRegexMatch(string? value, string pattern)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        try
        {
            return Regex.IsMatch(value, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static bool IsWildcardMatch(string? value, string wildcard)
    {
        var regex = "^" + Regex.Escape(wildcard).Replace("\\*", ".*") + "$";
        return IsRegexMatch(value, regex);
    }

    private static bool IsIpCidrMatch(RuleInput input, string cidr, bool sourceScope = false)
    {
        if (!TryGetIp(input, sourceScope, out var ip))
        {
            return false;
        }

        return IsIpInCidr(ip, cidr);
    }

    private static bool IsIpSuffixMatch(RuleInput input, string suffix, bool sourceScope = false)
    {
        if (!TryGetIp(input, sourceScope, out var ip))
        {
            return false;
        }

        return ip.ToString().EndsWith(suffix, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsGeoIpMatch(RuleInput input, string countryCode, bool sourceScope = false)
    {
        var value = sourceScope ? input.SourceCountryCode : input.DestinationCountryCode;
        return !string.IsNullOrWhiteSpace(value)
            && string.Equals(value, countryCode, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsGeoSiteMatch(RuleInput input, string payload)
        => input.DestinationGeoSiteTags is not null
            && input.DestinationGeoSiteTags.Any(tag => string.Equals(tag, payload, StringComparison.OrdinalIgnoreCase));

    private static bool IsAsnMatch(long? actualAsn, string payload)
        => long.TryParse(payload, out var expected) && actualAsn == expected;

    private static bool IsProcessMatch(ProcessRuleNode process, RuleInput input)
    {
        var value = process.Kind switch
        {
            RuleKind.ProcessName or RuleKind.ProcessNameRegex or RuleKind.ProcessNameWildcard => input.ProcessName,
            RuleKind.ProcessPath or RuleKind.ProcessPathRegex or RuleKind.ProcessPathWildcard => input.ProcessPath,
            _ => null,
        };

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (process.IsRegex)
        {
            return IsRegexMatch(value, process.Payload);
        }

        if (process.IsWildcard)
        {
            return IsWildcardMatch(value, process.Payload);
        }

        return IsLiteralEquals(value, process.Payload);
    }

    private static bool IsInboundMatch(InboundRuleNode inbound, RuleInput input)
        => inbound.Kind switch
        {
            RuleKind.InName => inbound.Values.Any(v => IsLiteralEquals(input.InboundName, v)),
            RuleKind.InType => inbound.Values.Any(v => IsLiteralEquals(input.InboundType, v)),
            RuleKind.InUser => inbound.Values.Any(v => IsLiteralEquals(input.InboundUser, v)),
            _ => false,
        };

    private static bool IsLiteralEquals(string? value, string payload)
        => !string.IsNullOrWhiteSpace(value)
            && string.Equals(value, payload, StringComparison.OrdinalIgnoreCase);

    private static IReadOnlyDictionary<string, string> MergeAttributes(
        IReadOnlyDictionary<string, string>? left,
        IReadOnlyDictionary<string, string>? right)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (left is not null)
        {
            foreach (var (key, value) in left)
            {
                result[key] = value;
            }
        }

        if (right is not null)
        {
            foreach (var (key, value) in right)
            {
                result[key] = value;
            }
        }

        return result;
    }

    private static bool TryGetIp(RuleInput input, bool sourceScope, out IPAddress ip)
    {
        var candidate = sourceScope ? input.SourceIp : input.DestinationIp;
        if (!string.IsNullOrWhiteSpace(candidate) && IPAddress.TryParse(candidate, out ip))
        {
            return true;
        }

        if (!sourceScope && IPAddress.TryParse(input.DestinationHost, out ip))
        {
            return true;
        }

        ip = IPAddress.None;
        return false;
    }

    private static bool IsIpInCidr(IPAddress ip, string cidr)
    {
        var parts = cidr.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || !IPAddress.TryParse(parts[0], out var network) || !int.TryParse(parts[1], out var prefixLength))
        {
            return false;
        }

        if (network.AddressFamily != ip.AddressFamily)
        {
            return false;
        }

        var totalBits = ip.AddressFamily == AddressFamily.InterNetwork ? 32 : 128;
        if (prefixLength < 0 || prefixLength > totalBits)
        {
            return false;
        }

        var ipBytes = ip.GetAddressBytes();
        var networkBytes = network.GetAddressBytes();
        var fullBytes = prefixLength / 8;
        var remainingBits = prefixLength % 8;

        for (var i = 0; i < fullBytes; i++)
        {
            if (ipBytes[i] != networkBytes[i])
            {
                return false;
            }
        }

        if (remainingBits == 0)
        {
            return true;
        }

        var mask = (byte)(0xFF << (8 - remainingBits));
        return (ipBytes[fullBytes] & mask) == (networkBytes[fullBytes] & mask);
    }
}
