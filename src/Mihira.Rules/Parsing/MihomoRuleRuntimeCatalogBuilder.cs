using Mihira.Config.Models.Runtime;
using Mihira.Core.Exceptions;
using Mihira.Rules.Models;

namespace Mihira.Rules.Parsing;

/// <summary>
/// 将 `Mihira.Config` 生成的 `RuleCatalogConfig` 转换为 Rules 模块可消费的运行时目录。
/// <para>
/// 当前阶段对齐 Mihomo `rules.ParseRule` 的类型分发、`RULE-SET` 参数语义、逻辑规则载荷结构。
/// 实际 Match 行为在后续批次继续补齐。
/// </para>
/// </summary>
public static class MihomoRuleRuntimeCatalogBuilder
{
    public static RuleRuntimeCatalog Build(RuleCatalogConfig catalog)
    {
        var providers = BuildProviders(catalog.Providers);
        var subRules = new Dictionary<string, IReadOnlyList<RuleNode>>(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, rules) in catalog.SubRules)
        {
            subRules[name] = rules.Select(r => BuildNode(r, providers)).ToList();
        }

        return new RuleRuntimeCatalog
        {
            Providers = new RuleProviderRuntimeCatalog { Providers = providers },
            SubRules = subRules,
            TopLevelRules = catalog.TopLevelRules.Select(r => BuildNode(r, providers)).ToList(),
        };
    }

    private static Dictionary<string, RuleProviderRuntimeNode> BuildProviders(
        IReadOnlyDictionary<string, RuleProviderDefinitionConfig> providerDefinitions)
    {
        var providers = new Dictionary<string, RuleProviderRuntimeNode>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, definition) in providerDefinitions)
        {
            var strategyKind = ResolveStrategyKind(definition);

            providers[name] = new RuleProviderRuntimeNode
            {
                Name = name,
                Behavior = definition.Behavior,
                Format = definition.Format,
                InlinePayload = definition.Payload.ToList(),
                DomainEntries = strategyKind == RuleProviderStrategyKind.Domain
                    ? NormalizeProviderEntries(definition.Payload)
                    : [],
                IpCidrEntries = strategyKind == RuleProviderStrategyKind.IpCidr
                    ? NormalizeProviderEntries(definition.Payload)
                    : [],
                ClassicalRuleNodes = strategyKind == RuleProviderStrategyKind.Classical
                    ? BuildClassicalProviderRules(definition.Payload, name)
                    : [],
                StrategyPlan = new RuleProviderStrategyPlan
                {
                    Kind = strategyKind,
                    SupportsMrs = strategyKind is RuleProviderStrategyKind.Domain or RuleProviderStrategyKind.IpCidr,
                    UsesParseRuleCallback = strategyKind == RuleProviderStrategyKind.Classical,
                    IsInlineBootstrapped = definition.Type == "inline",
                    UnsupportedRuleKinds = strategyKind == RuleProviderStrategyKind.Classical
                        ? [RuleKind.Match, RuleKind.RuleSet, RuleKind.SubRules]
                        : [],
                },
                BindingPlan = new RuleProviderBindingPlan
                {
                    RequiresRuleUpdateCallback = definition.Type != "inline",
                    SupportsFetcherLifecycle = definition.Type is "file" or "http",
                    SupportsInlineLifecycle = definition.Type == "inline",
                    RebuildsStrategyOnUpdate = definition.Type is "file" or "http",
                },
            };
        }

        return providers;
    }

    private static RuleProviderStrategyKind ResolveStrategyKind(RuleProviderDefinitionConfig definition)
    {
        if (definition.BehaviorPlan is not null)
        {
            return definition.BehaviorPlan.Kind switch
            {
                RuleProviderBehaviorKind.Domain => RuleProviderStrategyKind.Domain,
                RuleProviderBehaviorKind.IpCidr => RuleProviderStrategyKind.IpCidr,
                RuleProviderBehaviorKind.Classical => RuleProviderStrategyKind.Classical,
                _ => throw new MihiraRuleParseException("RULE_PROVIDER_BEHAVIOR_UNSUPPORTED", $"unsupported behavior type: {definition.Behavior}"),
            };
        }

        return definition.Behavior switch
        {
            "domain" => RuleProviderStrategyKind.Domain,
            "ipcidr" => RuleProviderStrategyKind.IpCidr,
            "classical" => RuleProviderStrategyKind.Classical,
            _ => throw new MihiraRuleParseException("RULE_PROVIDER_BEHAVIOR_UNSUPPORTED", $"unsupported behavior type: {definition.Behavior}"),
        };
    }

    private static IReadOnlyList<string> NormalizeProviderEntries(IReadOnlyList<string> payload)
    {
        var results = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in payload)
        {
            var normalized = item?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalized))
            {
                continue;
            }

            if (seen.Add(normalized))
            {
                results.Add(normalized);
            }
        }

        return results;
    }

    private static IReadOnlyList<RuleNode> BuildClassicalProviderRules(
        IReadOnlyList<string> payload,
        string providerName)
    {
        var rules = new List<RuleNode>();
        foreach (var expression in NormalizeProviderEntries(payload))
        {
            var parsed = MihomoRuleExpressionParser.ParseRulePayload(expression, needTarget: true);
            var kind = ParseKind(parsed.Type);
            EnsureClassicalProviderExpressionSupported(expression, providerName, needTarget: true);

            if (kind is RuleKind.And or RuleKind.Or or RuleKind.Not)
            {
                var childExpressions = ExtractLogicChildExpressions(kind, parsed.Payload);
                var childNodes = childExpressions
                    .Select(expr => BuildChildNodeFromExpression(expr, kind, providers: new Dictionary<string, RuleProviderRuntimeNode>(StringComparer.OrdinalIgnoreCase)))
                    .ToList();

                rules.Add(new LogicRuleNode
                {
                    Kind = kind,
                    Adapter = parsed.Target,
                    Payload = parsed.Payload,
                    OriginalText = expression,
                    Parameters = parsed.Parameters,
                    ProviderNames = [],
                    Expression = parsed.Payload,
                    ChildRuleExpressions = childExpressions,
                    ChildNodes = childNodes,
                    SubRuleName = null,
                });

                continue;
            }

            ValidateAtomicRule(kind, parsed.Payload, parsed.Parameters);
            rules.Add(BuildAtomicNode(
                kind,
                parsed.Target,
                parsed.Payload,
                expression,
                parsed.Parameters,
                []));
        }

        return rules;
    }

    private static void EnsureClassicalProviderExpressionSupported(string expression, string providerName, bool needTarget)
    {
        var parsed = MihomoRuleExpressionParser.ParseRulePayload(expression, needTarget);
        var kind = ParseKind(parsed.Type);
        if (kind is RuleKind.Match or RuleKind.RuleSet or RuleKind.SubRules)
        {
            throw new MihiraRuleParseException(
                "RULE_PROVIDER_CLASSICAL_KIND_UNSUPPORTED",
                $"rule-provider[{providerName}] classical payload contains unsupported rule type: {parsed.Type}");
        }

        if (kind is RuleKind.And or RuleKind.Or or RuleKind.Not)
        {
            foreach (var child in ExtractLogicChildExpressions(kind, parsed.Payload))
            {
                EnsureClassicalProviderExpressionSupported(child, providerName, needTarget: false);
            }
        }
    }

    private static RuleNode BuildNode(
        ParsedRuleConfig parsed,
        IReadOnlyDictionary<string, RuleProviderRuntimeNode> providers)
    {
        var kind = ParseKind(parsed.Type);

        if (kind == RuleKind.RuleSet)
        {
            var (isSrc, noResolveIp) = ParseRuleSetParams(parsed.Parameters);
            if (!providers.TryGetValue(parsed.Payload, out var provider))
            {
                throw new MihiraRuleParseException("RULE_PROVIDER_NOT_FOUND", $"rule provider not found: {parsed.Payload}");
            }
            return new RuleSetReferenceNode
            {
                Kind = kind,
                Adapter = parsed.Target,
                Payload = parsed.Payload,
                OriginalText = parsed.RawText,
                Parameters = parsed.Parameters,
                ProviderNames = parsed.ReferencedRuleProviders,
                RuleProviderName = parsed.Payload,
                IsSourceMode = isSrc,
                NoResolveIp = noResolveIp,
                Provider = provider,
            };
        }

        if (kind is RuleKind.And or RuleKind.Or or RuleKind.Not or RuleKind.SubRules)
        {
            var childExpressions = ExtractLogicChildExpressions(kind, parsed.Payload);
            ValidateLogicChildCount(kind, childExpressions.Count);

            var childNodes = childExpressions
                .Select(expr => BuildChildNodeFromExpression(expr, kind, providers))
                .ToList();

            return new LogicRuleNode
            {
                Kind = kind,
                Adapter = parsed.Target,
                Payload = parsed.Payload,
                OriginalText = parsed.RawText,
                Parameters = parsed.Parameters,
                ProviderNames = parsed.ReferencedRuleProviders,
                Expression = parsed.Payload,
                ChildRuleExpressions = childExpressions,
                ChildNodes = childNodes,
                SubRuleName = kind == RuleKind.SubRules ? parsed.Target : null,
            };
        }

        ValidateAtomicRule(kind, parsed.Payload, parsed.Parameters);

        return BuildAtomicNode(
            kind,
            parsed.Target,
            parsed.Payload,
            parsed.RawText,
            parsed.Parameters,
            parsed.ReferencedRuleProviders);
    }

    private static RuleNode BuildChildNodeFromExpression(
        string expression,
        RuleKind parentKind,
        IReadOnlyDictionary<string, RuleProviderRuntimeNode> providers)
    {
        var parsed = MihomoRuleExpressionParser.ParseRulePayload(expression, needTarget: false);
        var kind = ParseKind(parsed.Type);

        if (parentKind is RuleKind.And or RuleKind.Or or RuleKind.Not or RuleKind.SubRules)
        {
            if (kind is RuleKind.Match or RuleKind.SubRules)
            {
                throw new MihiraRuleParseException("RULE_LOGIC_UNSUPPORTED_CHILD", $"unsupported rule type [{parsed.Type}] on logic rule");
            }
        }

        if (kind == RuleKind.RuleSet)
        {
            var (isSrc, noResolveIp) = ParseRuleSetParams(parsed.Parameters);
            if (!providers.TryGetValue(parsed.Payload, out var provider))
            {
                throw new MihiraRuleParseException("RULE_PROVIDER_NOT_FOUND", $"rule provider not found: {parsed.Payload}");
            }
            return new RuleSetReferenceNode
            {
                Kind = kind,
                Adapter = string.Empty,
                Payload = parsed.Payload,
                OriginalText = expression,
                Parameters = parsed.Parameters,
                ProviderNames = [parsed.Payload],
                RuleProviderName = parsed.Payload,
                IsSourceMode = isSrc,
                NoResolveIp = noResolveIp,
                Provider = provider,
            };
        }

        if (kind is RuleKind.And or RuleKind.Or or RuleKind.Not or RuleKind.SubRules)
        {
            // 嵌套逻辑表达式
            var childExprs = ExtractLogicChildExpressions(kind, parsed.Payload);
            ValidateLogicChildCount(kind, childExprs.Count);
            var childNodes = childExprs.Select(e => BuildChildNodeFromExpression(e, kind, providers)).ToList();
            return new LogicRuleNode
            {
                Kind = kind,
                Adapter = string.Empty,
                Payload = parsed.Payload,
                OriginalText = expression,
                Parameters = parsed.Parameters,
                ProviderNames = [],
                Expression = parsed.Payload,
                ChildRuleExpressions = childExprs,
                ChildNodes = childNodes,
                SubRuleName = null,
            };
        }

        ValidateAtomicRule(kind, parsed.Payload, parsed.Parameters);
        return BuildAtomicNode(
            kind,
            string.Empty,
            parsed.Payload,
            expression,
            parsed.Parameters,
            []);
    }

    private static RuleKind ParseKind(string type)
        => type switch
        {
            "DOMAIN" => RuleKind.Domain,
            "DOMAIN-SUFFIX" => RuleKind.DomainSuffix,
            "DOMAIN-KEYWORD" => RuleKind.DomainKeyword,
            "DOMAIN-REGEX" => RuleKind.DomainRegex,
            "DOMAIN-WILDCARD" => RuleKind.DomainWildcard,
            "GEOSITE" => RuleKind.GeoSite,
            "GEOIP" => RuleKind.GeoIp,
            "SRC-GEOIP" => RuleKind.SrcGeoIp,
            "IP-ASN" => RuleKind.IpAsn,
            "SRC-IP-ASN" => RuleKind.SrcIpAsn,
            "IP-CIDR" => RuleKind.IpCidr,
            "IP-CIDR6" => RuleKind.IpCidr,
            "SRC-IP-CIDR" => RuleKind.SrcIpCidr,
            "IP-SUFFIX" => RuleKind.IpSuffix,
            "SRC-IP-SUFFIX" => RuleKind.SrcIpSuffix,
            "SRC-PORT" => RuleKind.SrcPort,
            "DST-PORT" => RuleKind.DstPort,
            "IN-PORT" => RuleKind.InPort,
            "DSCP" => RuleKind.Dscp,
            "IN-USER" => RuleKind.InUser,
            "IN-NAME" => RuleKind.InName,
            "IN-TYPE" => RuleKind.InType,
            "PROCESS-NAME" => RuleKind.ProcessName,
            "PROCESS-PATH" => RuleKind.ProcessPath,
            "PROCESS-NAME-REGEX" => RuleKind.ProcessNameRegex,
            "PROCESS-PATH-REGEX" => RuleKind.ProcessPathRegex,
            "PROCESS-NAME-WILDCARD" => RuleKind.ProcessNameWildcard,
            "PROCESS-PATH-WILDCARD" => RuleKind.ProcessPathWildcard,
            "RULE-SET" => RuleKind.RuleSet,
            "NETWORK" => RuleKind.Network,
            "UID" => RuleKind.Uid,
            "SUB-RULE" => RuleKind.SubRules,
            "MATCH" => RuleKind.Match,
            "AND" => RuleKind.And,
            "OR" => RuleKind.Or,
            "NOT" => RuleKind.Not,
            _ => throw new MihiraRuleParseException("RULE_TYPE_UNSUPPORTED", $"unsupported rule type: {type}"),
        };

    private static (bool isSrc, bool noResolveIp) ParseRuleSetParams(IReadOnlyList<string> parameters)
    {
        var isSrc = false;
        var noResolve = false;

        foreach (var p in parameters)
        {
            if (string.Equals(p, "src", StringComparison.OrdinalIgnoreCase))
            {
                isSrc = true;
            }
            else if (string.Equals(p, "no-resolve", StringComparison.OrdinalIgnoreCase))
            {
                noResolve = true;
            }
        }

        return (isSrc, noResolve);
    }

    private static void ValidateAtomicRule(RuleKind kind, string payload, IReadOnlyList<string> parameters)
    {
        // 对齐 Mihomo ParseRule：多数 Rule 构造函数会做参数校验；此处先做“可在 Rules 层独立完成”的校验。
        switch (kind)
        {
            case RuleKind.Domain:
            case RuleKind.DomainSuffix:
            case RuleKind.DomainKeyword:
            case RuleKind.DomainWildcard:
                if (string.IsNullOrWhiteSpace(payload))
                {
                    throw new MihiraRuleParseException("RULE_DOMAIN_PAYLOAD_EMPTY", "domain payload couldn't be empty");
                }
                break;
            case RuleKind.DomainRegex:
            case RuleKind.ProcessNameRegex:
            case RuleKind.ProcessPathRegex:
                if (string.IsNullOrWhiteSpace(payload))
                {
                    throw new MihiraRuleParseException("RULE_REGEX_PAYLOAD_EMPTY", "regex payload couldn't be empty");
                }
                MihomoRuleExpressionParser.ValidateRegex(payload);
                break;
            case RuleKind.ProcessName:
            case RuleKind.ProcessPath:
            case RuleKind.ProcessNameWildcard:
            case RuleKind.ProcessPathWildcard:
                if (string.IsNullOrWhiteSpace(payload))
                {
                    throw new MihiraRuleParseException("RULE_PROCESS_PAYLOAD_EMPTY", "process payload couldn't be empty");
                }
                break;
            case RuleKind.Network:
                if (!string.Equals(payload, "TCP", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(payload, "UDP", StringComparison.OrdinalIgnoreCase))
                {
                    throw new MihiraRuleParseException("RULE_NETWORK_INVALID", "unsupported network type, only TCP/UDP");
                }
                break;
            case RuleKind.Dscp:
                var ranges = UnsignedRanges.Parse(payload, maxValue: 63);
                if (ranges.Count == 0)
                {
                    throw new MihiraRuleParseException("RULE_DSCP_INVALID", "DSCP couldn't be negative or exceed 63");
                }
                break;
            case RuleKind.SrcPort:
            case RuleKind.DstPort:
            case RuleKind.InPort:
                var ports = UnsignedRanges.Parse(payload, maxValue: 65535);
                if (ports.Count == 0)
                {
                    throw new MihiraRuleParseException("RULE_PORT_INVALID", "port payload invalid");
                }
                break;
            case RuleKind.Uid:
                if (!OperatingSystem.IsLinux() && !OperatingSystem.IsAndroid())
                {
                    throw new MihiraRuleParseException("RULE_UID_UNSUPPORTED_PLATFORM", "uid rule not support this platform");
                }
                _ = UnsignedRanges.Parse(payload, maxValue: uint.MaxValue);
                break;
            case RuleKind.IpCidr:
            case RuleKind.SrcIpCidr:
                if (!IsValidIpPrefix(payload))
                {
                    throw new MihiraRuleParseException("RULE_IP_PREFIX_INVALID", "payloadRule error");
                }
                break;
            case RuleKind.IpSuffix:
            case RuleKind.SrcIpSuffix:
                if (string.IsNullOrWhiteSpace(payload))
                {
                    throw new MihiraRuleParseException("RULE_IP_SUFFIX_INVALID", "ip suffix couldn't be empty");
                }
                break;
            case RuleKind.IpAsn:
            case RuleKind.SrcIpAsn:
                if (!long.TryParse(payload, out var asn) || asn < 0)
                {
                    throw new MihiraRuleParseException("RULE_ASN_INVALID", "asn payload invalid");
                }
                break;
            case RuleKind.GeoIp:
            case RuleKind.SrcGeoIp:
                if (string.IsNullOrWhiteSpace(payload))
                {
                    throw new MihiraRuleParseException("RULE_GEOIP_INVALID", "geoip payload invalid");
                }
                break;
            case RuleKind.GeoSite:
                if (string.IsNullOrWhiteSpace(payload))
                {
                    throw new MihiraRuleParseException("RULE_GEOSITE_INVALID", "geosite payload invalid");
                }
                break;
            case RuleKind.InName:
            case RuleKind.InType:
            case RuleKind.InUser:
                ValidateSlashSeparatedNonEmpty(payload, kind);
                break;
            default:
                // 其他类型（GEOIP/GEOSITE/ASN/IPCIDR 等）需要依赖 geodata/mmdb；后续补齐时再严格对齐。
                break;
        }
    }

    private static RuleNode BuildAtomicNode(
        RuleKind kind,
        string adapter,
        string payload,
        string originalText,
        IReadOnlyList<string> parameters,
        IReadOnlyList<string> providerNames)
    {
        var semantics = BuildAtomicSemantics(kind, payload, parameters);
        var normalizedPayload = semantics.NormalizedPayload ?? payload;

        if (kind is RuleKind.GeoSite or RuleKind.GeoIp or RuleKind.SrcGeoIp or RuleKind.IpAsn or RuleKind.SrcIpAsn or RuleKind.IpCidr or RuleKind.SrcIpCidr or RuleKind.IpSuffix or RuleKind.SrcIpSuffix)
        {
            return new AddressRuleNode
            {
                Kind = kind,
                Adapter = adapter,
                Payload = payload,
                OriginalText = originalText,
                Parameters = parameters,
                ProviderNames = providerNames,
                IsSourceScope = semantics.IsSourceScope,
                NoResolveIp = semantics.NoResolveIp,
                RequiresGeoData = semantics.RequiresGeoData,
                RequiresMmdb = semantics.RequiresMmdb,
                NormalizedPayload = normalizedPayload,
            };
        }

        if (kind is RuleKind.ProcessName or RuleKind.ProcessPath or RuleKind.ProcessNameRegex or RuleKind.ProcessPathRegex or RuleKind.ProcessNameWildcard or RuleKind.ProcessPathWildcard)
        {
            return new ProcessRuleNode
            {
                Kind = kind,
                Adapter = adapter,
                Payload = payload,
                OriginalText = originalText,
                Parameters = parameters,
                ProviderNames = providerNames,
                RequiresProcessLookup = semantics.RequiresProcessLookup,
                IsRegex = semantics.IsRegexPayload,
                IsWildcard = semantics.IsWildcardPayload,
            };
        }

        if (kind is RuleKind.SrcPort or RuleKind.DstPort or RuleKind.InPort or RuleKind.Dscp or RuleKind.Uid)
        {
            return new RangeRuleNode
            {
                Kind = kind,
                Adapter = adapter,
                Payload = payload,
                OriginalText = originalText,
                Parameters = parameters,
                ProviderNames = providerNames,
                Ranges = UnsignedRanges.Parse(payload, GetRangeMax(kind))
                    .Select(r => new NumericRange { Start = r.start, End = r.end })
                    .ToList(),
            };
        }

        if (kind is RuleKind.InName or RuleKind.InType or RuleKind.InUser)
        {
            return new InboundRuleNode
            {
                Kind = kind,
                Adapter = adapter,
                Payload = payload,
                OriginalText = originalText,
                Parameters = parameters,
                ProviderNames = providerNames,
                Values = payload.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
                NormalizedPayload = normalizedPayload,
            };
        }

        if (kind == RuleKind.Network)
        {
            return new NetworkRuleNode
            {
                Kind = kind,
                Adapter = adapter,
                Payload = payload,
                OriginalText = originalText,
                Parameters = parameters,
                ProviderNames = providerNames,
                NormalizedNetwork = normalizedPayload,
            };
        }

        return new AtomicRuleNode
        {
            Kind = kind,
            Adapter = adapter,
            Payload = payload,
            OriginalText = originalText,
            Parameters = parameters,
            ProviderNames = providerNames,
            Semantics = semantics,
        };
    }

    private static AtomicRuleSemantics BuildAtomicSemantics(RuleKind kind, string payload, IReadOnlyList<string> parameters)
    {
        var (isSrc, noResolve) = ParseSrcNoResolveParams(parameters, kind);
        var normalizedPayload = NormalizePayload(kind, payload);

        var dependencyKeys = new List<string>();
        var requiresGeoData = kind is RuleKind.GeoSite or RuleKind.GeoIp or RuleKind.SrcGeoIp;
        var requiresMmdb = kind is RuleKind.IpAsn or RuleKind.SrcIpAsn;
        if (requiresGeoData)
        {
            dependencyKeys.Add("geodata");
        }
        if (requiresMmdb)
        {
            dependencyKeys.Add("mmdb");
        }
        if (kind is RuleKind.ProcessName or RuleKind.ProcessPath or RuleKind.ProcessNameRegex or RuleKind.ProcessPathRegex or RuleKind.ProcessNameWildcard or RuleKind.ProcessPathWildcard or RuleKind.Uid)
        {
            dependencyKeys.Add("process-lookup");
        }

        return new AtomicRuleSemantics
        {
            IsSourceScope = isSrc,
            NoResolveIp = noResolve,
            RequiresResolveIp = !noResolve && kind is RuleKind.GeoIp or RuleKind.IpAsn or RuleKind.IpCidr or RuleKind.IpSuffix,
            RequiresProcessLookup = dependencyKeys.Contains("process-lookup", StringComparer.Ordinal),
            RequiresGeoData = requiresGeoData,
            RequiresMmdb = requiresMmdb,
            IsRegexPayload = kind is RuleKind.DomainRegex or RuleKind.ProcessNameRegex or RuleKind.ProcessPathRegex,
            IsWildcardPayload = kind is RuleKind.DomainWildcard or RuleKind.ProcessNameWildcard or RuleKind.ProcessPathWildcard,
            IsRangePayload = kind is RuleKind.SrcPort or RuleKind.DstPort or RuleKind.InPort or RuleKind.Dscp or RuleKind.Uid,
            NormalizedPayload = normalizedPayload,
            DependencyKeys = dependencyKeys,
        };
    }

    private static (bool isSrc, bool noResolve) ParseSrcNoResolveParams(IReadOnlyList<string> parameters, RuleKind kind)
    {
        var isSrc = kind is RuleKind.SrcGeoIp or RuleKind.SrcIpAsn or RuleKind.SrcIpCidr or RuleKind.SrcIpSuffix;
        var noResolve = isSrc;

        foreach (var p in parameters)
        {
            if (string.Equals(p, "src", StringComparison.OrdinalIgnoreCase))
            {
                isSrc = true;
                noResolve = true;
            }
            else if (string.Equals(p, "no-resolve", StringComparison.OrdinalIgnoreCase) && !isSrc)
            {
                noResolve = true;
            }
        }

        return (isSrc, noResolve);
    }

    private static string? NormalizePayload(RuleKind kind, string payload)
    {
        return kind switch
        {
            RuleKind.DomainWildcard => payload.ToLowerInvariant(),
            RuleKind.GeoIp or RuleKind.SrcGeoIp => payload.ToLowerInvariant(),
            RuleKind.GeoSite => payload,
            RuleKind.Network => payload.ToUpperInvariant(),
            RuleKind.InType => payload.ToUpperInvariant(),
            _ => payload,
        };
    }

    private static ulong GetRangeMax(RuleKind kind)
        => kind switch
        {
            RuleKind.Dscp => 63,
            RuleKind.Uid => uint.MaxValue,
            _ => 65535,
        };

    private static void ValidateSlashSeparatedNonEmpty(string payload, RuleKind kind)
    {
        var items = payload.Split('/');
        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item))
            {
                var message = kind switch
                {
                    RuleKind.InName => "in name couldn't be empty",
                    RuleKind.InType => "in type couldn't be empty",
                    RuleKind.InUser => "in user couldn't be empty",
                    _ => "payload invalid",
                };
                throw new MihiraRuleParseException("RULE_SLASH_PAYLOAD_INVALID", message);
            }
        }
    }

    private static bool IsValidIpPrefix(string payload)
    {
        var parts = payload.Split('/', 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
        {
            return false;
        }

        if (!System.Net.IPAddress.TryParse(parts[0], out var ip))
        {
            return false;
        }

        if (!int.TryParse(parts[1], out var prefix))
        {
            return false;
        }

        return ip.AddressFamily switch
        {
            System.Net.Sockets.AddressFamily.InterNetwork => prefix is >= 0 and <= 32,
            System.Net.Sockets.AddressFamily.InterNetworkV6 => prefix is >= 0 and <= 128,
            _ => false,
        };
    }

    private static IReadOnlyList<string> ExtractLogicChildExpressions(RuleKind kind, string payload)
    {
        if (kind == RuleKind.SubRules)
        {
            payload = $"({payload})";
        }

        if (!payload.StartsWith('(') || !payload.EndsWith(')'))
        {
            throw new MihiraRuleParseException("RULE_LOGIC_PAYLOAD_INVALID", "payload format error");
        }

        var ranges = FindTopLevelSubRuleRanges(payload);
        return ranges
            .Select(r => payload[(r.start + 1)..r.end])
            .ToList();
    }

    private static IReadOnlyList<(int start, int end)> FindTopLevelSubRuleRanges(string payload)
    {
        var stack = new Stack<int>();
        var allRanges = new List<(int start, int end)>();
        for (var i = 0; i < payload.Length; i++)
        {
            var c = payload[i];
            if (c == '(')
            {
                stack.Push(i);
            }
            else if (c == ')')
            {
                if (stack.Count == 0)
                {
                    throw new MihiraRuleParseException("RULE_LOGIC_PAYLOAD_INVALID", "missing '('");
                }

                var start = stack.Pop();
                allRanges.Add((start, i));
            }
        }

        if (stack.Count != 0)
        {
            throw new MihiraRuleParseException("RULE_LOGIC_PAYLOAD_INVALID", "format error is missing )");
        }

        allRanges.Sort((a, b) => a.start.CompareTo(b.start));

        var result = new List<(int start, int end)>();
        foreach (var rr in allRanges)
        {
            if (rr.start == 0 && rr.end == payload.Length - 1)
            {
                continue;
            }

            var containInSub = result.Any(r => rr.start > r.start && rr.end < r.end);
            if (!containInSub)
            {
                result.Add(rr);
            }
        }

        return result;
    }

    private static void ValidateLogicChildCount(RuleKind kind, int count)
    {
        switch (kind)
        {
            case RuleKind.SubRules when count != 1:
                throw new MihiraRuleParseException("RULE_SUBRULE_CHILD_COUNT", "Sub-Rule rule must contain one rule");
            case RuleKind.Not when count != 1:
                throw new MihiraRuleParseException("RULE_NOT_CHILD_COUNT", "NOT rule must contain one rule");
            case RuleKind.And or RuleKind.Or when count < 2:
                throw new MihiraRuleParseException("RULE_LOGIC_CHILD_COUNT", $"{kind} rule must contain at least two rules");
        }
    }
}

internal static class MihomoRuleExpressionParser
{
    public static Parsed ParseRulePayload(string ruleRaw, bool needTarget)
    {
        var item = ruleRaw.Split(',').Select(x => x.Trim()).ToArray();
        var type = item.Length > 0 ? item[0].ToUpperInvariant() : string.Empty;

        string payload = string.Empty;
        string target = string.Empty;
        List<string> parameters = [];

        if (item.Length > 1)
        {
            switch (type)
            {
                case "MATCH":
                    target = item[1];
                    break;
                case "NOT":
                case "OR":
                case "AND":
                case "SUB-RULE":
                case "DOMAIN-REGEX":
                case "PROCESS-NAME-REGEX":
                case "PROCESS-PATH-REGEX":
                    if (needTarget)
                    {
                        var l = item.Length;
                        target = item[l - 1];
                        item = item.Take(l - 1).ToArray();
                    }
                    payload = string.Join(",", item.Skip(1));
                    break;
                default:
                    payload = item[1];
                    if (item.Length > 2)
                    {
                        if (needTarget)
                        {
                            target = item[2];
                            if (item.Length > 3)
                            {
                                parameters = item.Skip(3).ToList();
                            }
                        }
                        else
                        {
                            parameters = item.Skip(2).ToList();
                        }
                    }
                    break;
            }
        }

        return new Parsed
        {
            Type = type,
            Payload = payload,
            Target = target,
            Parameters = parameters,
        };
    }

    public static void ValidateRegex(string pattern)
    {
        try
        {
            _ = new System.Text.RegularExpressions.Regex(pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }
        catch (ArgumentException ex)
        {
            throw new MihiraRuleParseException("RULE_REGEX_INVALID", ex.Message);
        }
    }

    public sealed class Parsed
    {
        public required string Type { get; init; }
        public required string Payload { get; init; }
        public required string Target { get; init; }
        public required IReadOnlyList<string> Parameters { get; init; }
    }
}

internal static class UnsignedRanges
{
    public static IReadOnlyList<(ulong start, ulong end)> Parse(string expression, ulong maxValue)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            return [];
        }

        var results = new List<(ulong start, ulong end)>();
        foreach (var raw in expression.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var part = raw.Trim();
            if (part.Length == 0)
            {
                continue;
            }

            if (part.Contains('-', StringComparison.Ordinal))
            {
                var pieces = part.Split('-', 2, StringSplitOptions.TrimEntries);
                if (!ulong.TryParse(pieces[0], out var s) || !ulong.TryParse(pieces[1], out var e))
                {
                    continue;
                }

                if (s > e || e > maxValue)
                {
                    continue;
                }

                results.Add((s, e));
            }
            else
            {
                if (!ulong.TryParse(part, out var v) || v > maxValue)
                {
                    continue;
                }
                results.Add((v, v));
            }
        }

        return results;
    }
}

/// <summary>
/// Rules 解析异常。
/// </summary>
public sealed class MihiraRuleParseException : MihiraException
{
    public MihiraRuleParseException(string errorCode, string message)
        : base(errorCode, message)
    {
    }
}
