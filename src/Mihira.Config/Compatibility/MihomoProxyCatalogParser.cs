using Mihira.Config.Exceptions;
using Mihira.Config.Models.Raw;
using Mihira.Config.Models.Runtime;
using System.Text.RegularExpressions;

namespace Mihira.Config.Compatibility;

/// <summary>
/// 迁移自 Mihomo `parseProxies` 以及 `config/utils.go` 中组 DAG / dialer-proxy 校验的 C# 兼容实现。
/// <para>
/// 当前阶段只完成 Config 必须承担的“结构性语义”：
/// 名称约束、拓扑顺序、保留名、默认注入、引用校验。
/// 真正的协议实例创建与 provider/group 运行时行为，延后到后续模块继续 1:1 补齐。
/// </para>
/// </summary>
internal static class MihomoProxyCatalogParser
{
    private const string ReservedProviderName = "default";
    private const string DefaultTestUrl = "https://www.gstatic.com/generate_204";

    public static ProxyCatalogConfig Parse(MihomoRawConfig raw)
    {
        var definitions = new Dictionary<string, ProxyDefinitionConfig>(StringComparer.OrdinalIgnoreCase);
        var providerDefinitions = new Dictionary<string, ProxyProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase);
        var groupDefinitions = new Dictionary<string, ProxyGroupDefinitionConfig>(StringComparer.OrdinalIgnoreCase);
        var proxyOrder = new List<string>();
        var allProxies = new List<string>();
        var hasGlobal = false;

        AddBuiltin(definitions, "DIRECT", "direct");
        AddBuiltin(definitions, "REJECT", "reject");
        AddBuiltin(definitions, "REJECT-DROP", "reject-drop");
        AddBuiltin(definitions, "COMPATIBLE", "compatible");
        AddBuiltin(definitions, "PASS", "pass");
        proxyOrder.Add("DIRECT");
        proxyOrder.Add("REJECT");

        foreach (var (mapping, index) in raw.Proxies.Select((item, index) => (item, index)))
        {
            var name = GetRequiredString(mapping, "name", $"proxy {index}: missing name");
            var kind = GetRequiredString(mapping, "type", $"proxy {index}: missing type");

            if (definitions.ContainsKey(name))
            {
                throw new MihiraConfigException("CONFIG_PROXY_DUPLICATE_NAME", $"proxy {name} is the duplicate name");
            }

            definitions[name] = new ProxyDefinitionConfig
            {
                Name = name,
                Kind = kind,
                IsBuiltin = false,
                IsProxyGroup = false,
                DialerProxy = GetOptionalString(mapping, "dialer-proxy"),
                RawMapping = CloneDictionary(mapping),
            };
            proxyOrder.Add(name);
            allProxies.Add(name);
        }

        foreach (var (mapping, index) in raw.ProxyGroups.Select((item, index) => (item, index)))
        {
            var name = GetRequiredString(mapping, "name", $"proxy group {index}: missing name");
            if (string.Equals(name, "GLOBAL", StringComparison.Ordinal))
            {
                hasGlobal = true;
            }

            proxyOrder.Add(name);
        }

        var sortedGroups = SortProxyGroups(raw.ProxyGroups.Select(CloneDictionary).ToList());

        foreach (var (name, mapping) in raw.ProxyProviders)
        {
            if (string.Equals(name, ReservedProviderName, StringComparison.Ordinal))
            {
                throw new MihiraConfigException(
                    "CONFIG_PROVIDER_RESERVED_NAME",
                    $"can not defined a provider called `{ReservedProviderName}`");
            }

            providerDefinitions[name] = ParseProxyProvider(name, mapping);
        }

        var allProviders = providerDefinitions.Keys.OrderBy(x => x, StringComparer.Ordinal).ToList();
        allProxies.Sort(StringComparer.Ordinal);

        foreach (var (mapping, index) in sortedGroups.Select((item, index) => (item, index)))
        {
            var name = GetRequiredString(mapping, "name", $"proxy group {index}: missing name");
            if (definitions.ContainsKey(name))
            {
                throw new MihiraConfigException("CONFIG_PROXY_GROUP_DUPLICATE_NAME", $"proxy group {name}: the duplicate name");
            }

            definitions[name] = new ProxyDefinitionConfig
            {
                Name = name,
                Kind = GetOptionalString(mapping, "type") ?? "group",
                IsBuiltin = false,
                IsProxyGroup = true,
                DialerProxy = null,
                RawMapping = CloneDictionary(mapping),
            };

            groupDefinitions[name] = ParseProxyGroupDefinition(
                name,
                mapping,
                allProxies,
                allProviders,
                providerDefinitions,
                definitions);
        }

        providerDefinitions[ReservedProviderName] = new ProxyProviderDefinitionConfig
        {
            Name = ReservedProviderName,
            Type = "compatible",
            Path = string.Empty,
            Url = string.Empty,
            Proxy = string.Empty,
            IntervalSeconds = 0,
            Filter = string.Empty,
            ExcludeFilter = string.Empty,
            ExcludeType = string.Empty,
            DialerProxy = string.Empty,
            SizeLimit = 0,
            Payload = [],
            FilterExpressions = [],
            ExcludeFilterExpressions = [],
            HealthCheck = new ProxyProviderHealthCheckConfig
            {
                Enable = false,
                Url = string.Empty,
                IntervalSeconds = 0,
                Timeout = 0,
                Lazy = true,
                ExpectedStatus = string.Empty,
            },
            Override = EmptyOverride(),
            Header = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
            FetchPlan = new ProxyProviderFetchPlanConfig
            {
                VehicleType = "compatible",
                SupportsUpdate = false,
                UsesRemoteSource = false,
                UsesInlinePayload = false,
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
                PathSafety = CreatePathSafetyPlan(string.Empty, string.Empty, false),
            },
            RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["kind"] = "compatible-provider",
                ["proxy-count"] = proxyOrder.Count(name => definitions.TryGetValue(name, out var d) && !string.Equals(d.Kind, "pass", StringComparison.OrdinalIgnoreCase)),
            },
        };

        if (!hasGlobal)
        {
            definitions["GLOBAL"] = new ProxyDefinitionConfig
            {
                Name = "GLOBAL",
                Kind = "selector",
                IsBuiltin = false,
                IsProxyGroup = true,
                DialerProxy = null,
                RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["name"] = "GLOBAL",
                    ["type"] = "selector",
                    ["use"] = new List<string> { ReservedProviderName },
                },
            };

            groupDefinitions["GLOBAL"] = new ProxyGroupDefinitionConfig
            {
                Name = "GLOBAL",
                Type = "select",
                Proxies = [],
                Use = [ReservedProviderName],
                Url = string.Empty,
                IntervalSeconds = 0,
                Timeout = 0,
                MaxFailedTimes = 0,
                Lazy = true,
                DisableUdp = false,
                Filter = string.Empty,
                ExcludeFilter = string.Empty,
                ExcludeType = string.Empty,
                ExpectedStatus = string.Empty,
                IncludeAll = false,
                IncludeAllProxies = false,
                IncludeAllProviders = false,
                Hidden = false,
                Icon = string.Empty,
                FilterExpressions = [],
                ExcludeFilterExpressions = [],
                EffectiveUrl = DefaultTestUrl,
                EffectiveIntervalSeconds = 0,
                EffectiveExpectedStatus = "*",
                EffectiveUseProviders = [ReservedProviderName],
                EffectiveProxies = [],
                RegistersHealthCheckToProviders = false,
                ProviderHealthCheckRegistration = null,
                RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["name"] = "GLOBAL",
                    ["type"] = "selector",
                    ["use"] = new List<string> { ReservedProviderName },
                },
            };
        }

        ValidateDialerProxies(definitions);

        return new ProxyCatalogConfig
        {
            Definitions = definitions,
            Providers = providerDefinitions,
            Groups = groupDefinitions,
            OrderedProxyNames = proxyOrder,
            AllProxyNames = allProxies,
            AllProviderNames = allProviders,
            HasGlobalGroup = hasGlobal,
        };
    }

    private static void AddBuiltin(IDictionary<string, ProxyDefinitionConfig> definitions, string name, string kind)
    {
        definitions[name] = new ProxyDefinitionConfig
        {
            Name = name,
            Kind = kind,
            IsBuiltin = true,
            IsProxyGroup = false,
            DialerProxy = null,
            RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["name"] = name,
                ["type"] = kind,
            },
        };
    }

    private static List<Dictionary<string, object?>> SortProxyGroups(List<Dictionary<string, object?>> groupsConfig)
    {
        var graph = new Dictionary<string, GraphNode>(StringComparer.Ordinal);

        foreach (var mapping in groupsConfig)
        {
            var option = ParseGroupCommonOption(mapping);
            var groupName = option.Name;

            if (graph.TryGetValue(groupName, out var existing))
            {
                if (existing.Data is not null)
                {
                    throw new MihiraConfigException("CONFIG_PROXY_GROUP_DUPLICATE_NAME", $"ProxyGroup {groupName}: duplicate group name");
                }

                existing.Data = mapping;
                existing.Option = option;
            }
            else
            {
                graph[groupName] = new GraphNode { Data = mapping, Option = option, Indegree = 0, Topo = -1 };
            }

            foreach (var proxy in option.Proxies)
            {
                if (graph.TryGetValue(proxy, out var child))
                {
                    child.Indegree++;
                }
                else
                {
                    graph[proxy] = new GraphNode { Data = null, Option = null, Indegree = 1, Topo = -1 };
                }
            }
        }

        var index = 0;
        var queue = new Queue<string>(graph.Where(x => x.Value.Indegree == 0).Select(x => x.Key));
        while (queue.Count > 0)
        {
            var name = queue.Dequeue();
            var node = graph[name];
            if (node.Option is not null)
            {
                index++;
                groupsConfig[groupsConfig.Count - index] = node.Data!;

                foreach (var proxy in node.Option.Proxies)
                {
                    var child = graph[proxy];
                    child.Indegree--;
                    if (child.Indegree == 0)
                    {
                        queue.Enqueue(proxy);
                    }
                }
            }

            graph.Remove(name);
        }

        if (graph.Count == 0)
        {
            return groupsConfig;
        }

        foreach (var (name, node) in graph.ToList())
        {
            if (node.Option is null || node.Option.Proxies.Count == 0)
            {
                continue;
            }

            foreach (var proxy in node.Option.Proxies)
            {
                node.Outdegree++;
                var child = graph[proxy];
                child.From ??= [];
                child.From.Add(name);
            }
        }

        queue = new Queue<string>(graph.Where(x => x.Value.Outdegree == 0).Select(x => x.Key));
        while (queue.Count > 0)
        {
            var name = queue.Dequeue();
            var node = graph[name];
            if (node.From is not null)
            {
                foreach (var from in node.From)
                {
                    graph[from].Outdegree--;
                    if (graph[from].Outdegree == 0)
                    {
                        queue.Enqueue(from);
                    }
                }
            }

            graph.Remove(name);
        }

        var loopElements = graph.Keys.ToList();
        throw new MihiraConfigException(
            "CONFIG_PROXY_GROUP_LOOP",
            $"loop is detected in ProxyGroup, please check following ProxyGroups: [{string.Join(", ", loopElements)}]");
    }

    private static GroupCommonOption ParseGroupCommonOption(Dictionary<string, object?> mapping)
    {
        return new GroupCommonOption
        {
            Name = GetOptionalString(mapping, "name") ?? string.Empty,
            Type = GetOptionalString(mapping, "type") ?? string.Empty,
            Proxies = mapping.TryGetValue("proxies", out var proxiesValue) ? ToStringList(proxiesValue) : [],
            Use = mapping.TryGetValue("use", out var useValue) ? ToStringList(useValue) : [],
            Url = GetOptionalString(mapping, "url") ?? string.Empty,
            Interval = GetOptionalInt(mapping, "interval") ?? 0,
            TestTimeout = GetOptionalInt(mapping, "timeout") ?? 0,
            MaxFailedTimes = GetOptionalInt(mapping, "max-failed-times") ?? 0,
            Lazy = GetOptionalBool(mapping, "lazy") ?? true,
            DisableUdp = GetOptionalBool(mapping, "disable-udp") ?? false,
            Filter = GetOptionalString(mapping, "filter") ?? string.Empty,
            ExcludeFilter = GetOptionalString(mapping, "exclude-filter") ?? string.Empty,
            ExcludeType = GetOptionalString(mapping, "exclude-type") ?? string.Empty,
            ExpectedStatus = GetOptionalString(mapping, "expected-status") ?? string.Empty,
            IncludeAll = GetOptionalBool(mapping, "include-all") ?? false,
            IncludeAllProxies = GetOptionalBool(mapping, "include-all-proxies") ?? false,
            IncludeAllProviders = GetOptionalBool(mapping, "include-all-providers") ?? false,
            Hidden = GetOptionalBool(mapping, "hidden") ?? false,
            Icon = GetOptionalString(mapping, "icon") ?? string.Empty,
        };
    }

    private static ProxyProviderDefinitionConfig ParseProxyProvider(string name, Dictionary<string, object?> mapping)
    {
        var type = GetOptionalString(mapping, "type") ?? string.Empty;
        if (!string.Equals(type, "file", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(type, "http", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(type, "inline", StringComparison.OrdinalIgnoreCase))
        {
            throw new MihiraConfigException("CONFIG_PROXY_PROVIDER_VEHICLE_TYPE", $"unsupport vehicle type: {type}");
        }

        var filterExpressions = ParseRegexExpressions(GetOptionalString(mapping, "filter"), "CONFIG_PROXY_PROVIDER_FILTER_REGEX");
        var excludeFilterExpressions = ParseRegexExpressions(GetOptionalString(mapping, "exclude-filter"), "CONFIG_PROXY_PROVIDER_EXCLUDE_FILTER_REGEX");
        var filterPlan = CreateRegexPlan(GetOptionalString(mapping, "filter"), filterExpressions);
        var excludeFilterPlan = CreateRegexPlan(GetOptionalString(mapping, "exclude-filter"), excludeFilterExpressions);
        var excludeTypeRaw = GetOptionalString(mapping, "exclude-type") ?? string.Empty;
        var excludeTypes = ParseExcludeTypes(excludeTypeRaw);
        var excludeTypePlan = CreateExcludeTypePlan(excludeTypeRaw, excludeTypes);
        var dialerProxy = GetOptionalString(mapping, "dialer-proxy") ?? string.Empty;

        var healthCheck = mapping.TryGetValue("health-check", out var hcValue) && hcValue is Dictionary<string, object?> hcMap
            ? ParseHealthCheck(hcMap)
            : new ProxyProviderHealthCheckConfig
            {
                Enable = false,
                Url = string.Empty,
                IntervalSeconds = 0,
                Timeout = 0,
                Lazy = true,
                ExpectedStatus = string.Empty,
            };

        return new ProxyProviderDefinitionConfig
        {
            Name = name,
            Type = type,
            Path = GetOptionalString(mapping, "path") ?? string.Empty,
            Url = GetOptionalString(mapping, "url") ?? string.Empty,
            Proxy = GetOptionalString(mapping, "proxy") ?? string.Empty,
            IntervalSeconds = GetOptionalInt(mapping, "interval") ?? 0,
            Filter = GetOptionalString(mapping, "filter") ?? string.Empty,
            ExcludeFilter = GetOptionalString(mapping, "exclude-filter") ?? string.Empty,
            ExcludeType = excludeTypeRaw,
            ExcludeTypes = excludeTypes,
            DialerProxy = dialerProxy,
            SizeLimit = GetOptionalLong(mapping, "size-limit") ?? 0,
            Payload = GetObjectList(mapping, "payload"),
            FilterExpressions = filterExpressions,
            ExcludeFilterExpressions = excludeFilterExpressions,
            FilterPlan = filterPlan,
            ExcludeFilterPlan = excludeFilterPlan,
            ExcludeTypePlan = excludeTypePlan,
            ParsePipeline = new ProxyProviderParsePipelineConfig
            {
                ExcludeTypes = excludeTypes,
                FilterRegexes = filterExpressions,
                ExcludeFilterRegexes = excludeFilterExpressions,
                FilterPlan = filterPlan,
                ExcludeFilterPlan = excludeFilterPlan,
                ExcludeTypePlan = excludeTypePlan,
                DialerProxyInjection = dialerProxy,
                RequiresAtLeastOneMatchWhenFilterProvided = !string.IsNullOrWhiteSpace(GetOptionalString(mapping, "filter")),
                OverridePlan = mapping.TryGetValue("override", out var overrideValue2) && overrideValue2 is Dictionary<string, object?> overrideMap2
                    ? ParseOverride(overrideMap2)
                    : EmptyOverride(),
            },
            HealthCheck = healthCheck,
            Override = mapping.TryGetValue("override", out var overrideValue) && overrideValue is Dictionary<string, object?> overrideMap
                ? ParseOverride(overrideMap)
                : EmptyOverride(),
            Header = GetHeaderMap(mapping, "header"),
            FetchPlan = BuildFetchPlan(type, mapping),
            RawMapping = CloneDictionary(mapping),
        };
    }

    private static ProxyGroupDefinitionConfig ParseProxyGroupDefinition(
        string groupName,
        Dictionary<string, object?> mapping,
        IReadOnlyList<string> allProxies,
        IReadOnlyList<string> allProviders,
        IReadOnlyDictionary<string, ProxyProviderDefinitionConfig> providerDefinitions,
        IReadOnlyDictionary<string, ProxyDefinitionConfig> proxyDefinitions)
    {
        var option = ParseGroupCommonOption(mapping);

        if (string.IsNullOrWhiteSpace(option.Type) || string.IsNullOrWhiteSpace(option.Name))
        {
            throw new MihiraConfigException("CONFIG_PROXY_GROUP_FORMAT", "format error");
        }

        if (option.IncludeAll)
        {
            option.IncludeAllProviders = true;
            option.IncludeAllProxies = true;
        }

        if (option.IncludeAllProviders)
        {
            option.Use = allProviders.ToList();
        }

        if (option.IncludeAllProxies)
        {
            option.Proxies = ExpandIncludedProxies(allProxies, option.Filter, option.ExcludeFilter);
            if (option.Proxies.Count == 0 && option.Use.Count == 0)
            {
                option.Proxies = ["COMPATIBLE"];
            }
        }

        if (option.Proxies.Count == 0 && option.Use.Count == 0)
        {
            throw new MihiraConfigException("CONFIG_PROXY_GROUP_MISSING_PROXY", $"{groupName}: `use` or `proxies` missing");
        }

        var effectiveExpectedStatus = string.IsNullOrWhiteSpace(option.ExpectedStatus) ? "*" : option.ExpectedStatus.Trim();
        var groupFilterRegexes = ParseRegexExpressions(option.Filter, "CONFIG_PROXY_GROUP_FILTER_REGEX");
        var groupExcludeFilterRegexes = ParseRegexExpressions(option.ExcludeFilter, "CONFIG_PROXY_GROUP_EXCLUDE_FILTER_REGEX");
        var groupFilterPlan = CreateRegexPlan(option.Filter, groupFilterRegexes);
        var groupExcludeFilterPlan = CreateRegexPlan(option.ExcludeFilter, groupExcludeFilterRegexes);
        var expectedStatusPlan = ParseExpectedStatusPlan(option.ExpectedStatus, "CONFIG_PROXY_GROUP_EXPECTED_STATUS_INVALID");
        var effectiveExpectedStatusPlan = ParseExpectedStatusPlan(effectiveExpectedStatus, "CONFIG_PROXY_GROUP_EXPECTED_STATUS_INVALID");
        var effectiveUrl = option.Url;
        var registersHealthCheck = false;
        ProviderHealthCheckRegistrationPlanConfig? registrationPlan = null;

        if (option.Use.Count != 0)
        {
            foreach (var providerName in option.Use)
            {
                if (!providerDefinitions.TryGetValue(providerName, out var provider))
                {
                    throw new MihiraConfigException("CONFIG_PROXY_GROUP_PROVIDER_NOT_FOUND", $"{groupName}: '{providerName}' not found");
                }

                if (string.Equals(provider.Type, "compatible", StringComparison.OrdinalIgnoreCase))
                {
                    throw new MihiraConfigException("CONFIG_PROXY_GROUP_USE_COMPATIBLE", $"proxy group {providerName} can't contains in `use`");
                }
            }

            if (string.IsNullOrWhiteSpace(effectiveUrl))
            {
                effectiveUrl = option.Use
                    .Select(name => providerDefinitions[name].HealthCheck.Url)
                    .FirstOrDefault(url => !string.IsNullOrWhiteSpace(url))
                    ?? DefaultTestUrl;
            }
            else
            {
                registersHealthCheck = true;
                registrationPlan = new ProviderHealthCheckRegistrationPlanConfig
                {
                    Url = effectiveUrl,
                    ExpectedStatus = effectiveExpectedStatus,
                    ExpectedStatusPlan = effectiveExpectedStatusPlan,
                    FilterRegexes = groupFilterRegexes,
                    FilterPlan = groupFilterPlan,
                    IntervalSeconds = option.Interval,
                    TargetProviders = option.Use.ToList(),
                };
            }
        }

        if (option.Proxies.Count != 0)
        {
            foreach (var proxyName in option.Proxies)
            {
                if (!proxyDefinitions.ContainsKey(proxyName))
                {
                    throw new MihiraConfigException("CONFIG_PROXY_GROUP_PROXY_NOT_FOUND", $"{groupName}: '{proxyName}' not found");
                }
            }

            if (providerDefinitions.ContainsKey(groupName))
            {
                throw new MihiraConfigException("CONFIG_PROXY_GROUP_DUPLICATE_PROVIDER", $"{groupName}: duplicate provider name");
            }

            if (string.IsNullOrWhiteSpace(effectiveUrl))
            {
                effectiveUrl = DefaultTestUrl;
            }

            if (!string.Equals(option.Type, "select", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(option.Type, "relay", StringComparison.OrdinalIgnoreCase)
                && option.Interval == 0)
            {
                option.Interval = 300;
            }
        }

        return new ProxyGroupDefinitionConfig
        {
            Name = option.Name,
            Type = option.Type,
            Proxies = option.Proxies.ToList(),
            Use = option.Use.ToList(),
            Url = option.Url,
            IntervalSeconds = option.Interval,
            Timeout = option.TestTimeout,
            MaxFailedTimes = option.MaxFailedTimes,
            Lazy = option.Lazy,
            DisableUdp = option.DisableUdp,
            Filter = option.Filter,
            ExcludeFilter = option.ExcludeFilter,
            ExcludeType = option.ExcludeType,
            ExpectedStatus = option.ExpectedStatus,
            IncludeAll = option.IncludeAll,
            IncludeAllProxies = option.IncludeAllProxies,
            IncludeAllProviders = option.IncludeAllProviders,
            Hidden = option.Hidden,
            Icon = option.Icon,
            FilterExpressions = groupFilterRegexes,
            ExcludeFilterExpressions = groupExcludeFilterRegexes,
            FilterPlan = groupFilterPlan,
            ExcludeFilterPlan = groupExcludeFilterPlan,
            ExpectedStatusPlan = expectedStatusPlan,
            EffectiveUrl = effectiveUrl,
            EffectiveIntervalSeconds = option.Interval,
            EffectiveExpectedStatus = effectiveExpectedStatus,
            EffectiveExpectedStatusPlan = effectiveExpectedStatusPlan,
            EffectiveUseProviders = option.Use.ToList(),
            EffectiveProxies = option.Proxies.ToList(),
            RegistersHealthCheckToProviders = registersHealthCheck,
            ProviderHealthCheckRegistration = registrationPlan,
            RawMapping = CloneDictionary(mapping),
        };
    }

    private static List<string> ExpandIncludedProxies(
        IReadOnlyList<string> allProxies,
        string filterExpression,
        string excludeFilterExpression)
    {
        var filterRegexes = ParseRegexExpressions(filterExpression, "CONFIG_PROXY_GROUP_FILTER_REGEX");
        var excludeRegexes = ParseRegexExpressions(excludeFilterExpression, "CONFIG_PROXY_GROUP_EXCLUDE_FILTER_REGEX");

        if (filterRegexes.Count == 0 && excludeRegexes.Count == 0)
        {
            return allProxies.ToList();
        }

        var result = new List<string>();
        foreach (var proxy in allProxies)
        {
            if (excludeRegexes.Any(filter => Regex.IsMatch(proxy, filter, RegexOptions.IgnoreCase)))
            {
                continue;
            }

            if (filterRegexes.Count == 0 || filterRegexes.Any(filter => Regex.IsMatch(proxy, filter, RegexOptions.IgnoreCase)))
            {
                result.Add(proxy);
            }
        }

        return result;
    }

    private static ProxyOverrideConfig ParseOverride(Dictionary<string, object?> mapping)
    {
        var nameRules = new List<ProxyNameRewriteRuleConfig>();
        if (mapping.TryGetValue("proxy-name", out var proxyNameValue) && proxyNameValue is IEnumerable<object> rewriteItems)
        {
            foreach (var item in rewriteItems)
            {
                if (item is not Dictionary<string, object?> ruleMap)
                {
                    continue;
                }

                var pattern = GetOptionalString(ruleMap, "pattern") ?? string.Empty;
                var target = GetOptionalString(ruleMap, "target") ?? string.Empty;
                if (string.IsNullOrWhiteSpace(pattern))
                {
                    continue;
                }

                ValidateRegex(pattern, "CONFIG_PROXY_OVERRIDE_PATTERN_REGEX");
                nameRules.Add(new ProxyNameRewriteRuleConfig
                {
                    Pattern = pattern,
                    Target = target,
                });
            }
        }

        return new ProxyOverrideConfig
        {
            Tfo = GetOptionalBool(mapping, "tfo"),
            Mptcp = GetOptionalBool(mapping, "mptcp"),
            Udp = GetOptionalBool(mapping, "udp"),
            UdpOverTcp = GetOptionalBool(mapping, "udp-over-tcp"),
            Up = GetOptionalString(mapping, "up"),
            Down = GetOptionalString(mapping, "down"),
            DialerProxy = GetOptionalString(mapping, "dialer-proxy"),
            SkipCertVerify = GetOptionalBool(mapping, "skip-cert-verify"),
            InterfaceName = GetOptionalString(mapping, "interface-name"),
            RoutingMark = GetOptionalInt(mapping, "routing-mark"),
            IpVersion = GetOptionalString(mapping, "ip-version"),
            AdditionalPrefix = GetOptionalString(mapping, "additional-prefix"),
            AdditionalSuffix = GetOptionalString(mapping, "additional-suffix"),
            ProxyNameRules = nameRules,
            RawMapping = CloneDictionary(mapping),
        };
    }

    private static ProxyOverrideConfig EmptyOverride()
        => new()
        {
            Tfo = null,
            Mptcp = null,
            Udp = null,
            UdpOverTcp = null,
            Up = null,
            Down = null,
            DialerProxy = null,
            SkipCertVerify = null,
            InterfaceName = null,
            RoutingMark = null,
            IpVersion = null,
            AdditionalPrefix = null,
            AdditionalSuffix = null,
            ProxyNameRules = [],
            RawMapping = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
        };

    private static ProxyProviderFetchPlanConfig BuildFetchPlan(string type, IReadOnlyDictionary<string, object?> mapping)
    {
        var path = GetOptionalString(mapping, "path") ?? string.Empty;
        var url = GetOptionalString(mapping, "url") ?? string.Empty;
        var interval = GetOptionalInt(mapping, "interval") ?? 0;
        var sizeLimit = GetOptionalLong(mapping, "size-limit") ?? 0;
        var proxy = GetOptionalString(mapping, "proxy") ?? string.Empty;

        if ((string.Equals(type, "file", StringComparison.OrdinalIgnoreCase) || string.Equals(type, "http", StringComparison.OrdinalIgnoreCase))
            && !string.IsNullOrWhiteSpace(path))
        {
            EnsureSafePath(path);
        }

        return new ProxyProviderFetchPlanConfig
        {
            VehicleType = type,
            SupportsUpdate = string.Equals(type, "http", StringComparison.OrdinalIgnoreCase) || string.Equals(type, "file", StringComparison.OrdinalIgnoreCase),
            UsesRemoteSource = string.Equals(type, "http", StringComparison.OrdinalIgnoreCase),
            UsesInlinePayload = string.Equals(type, "inline", StringComparison.OrdinalIgnoreCase),
            ResolvedPath = ResolveProviderPath(type, path, url),
            SourceUrl = url,
            RefreshIntervalSeconds = interval,
            DownloadProxy = proxy,
            SizeLimit = sizeLimit,
            Lifecycle = BuildLifecyclePlan(type, interval),
            PathSafety = CreatePathSafetyPlan(path, ResolveProviderPath(type, path, url), string.Equals(type, "file", StringComparison.OrdinalIgnoreCase) || string.Equals(type, "http", StringComparison.OrdinalIgnoreCase)),
        };
    }

    private static string ResolveProviderPath(string type, string path, string url)
    {
        if (string.Equals(type, "inline", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(path))
        {
            return NormalizeResolvedPath(path);
        }

        if (string.Equals(type, "http", StringComparison.OrdinalIgnoreCase))
        {
            return NormalizeResolvedPath($"proxies/{ComputeStableHash(url)}.cache");
        }

        return string.IsNullOrWhiteSpace(path) ? NormalizeResolvedPath(string.Empty) : NormalizeResolvedPath(path);
    }

    private static ProviderLifecyclePlanConfig BuildLifecyclePlan(string type, int interval)
    {
        var isFile = string.Equals(type, "file", StringComparison.OrdinalIgnoreCase);
        var isHttp = string.Equals(type, "http", StringComparison.OrdinalIgnoreCase);
        var minBackoff = interval > 0 && interval < 10 ? interval : 10;
        if (!isFile && !isHttp)
        {
            minBackoff = 0;
        }

        return new ProviderLifecyclePlanConfig
        {
            InitialReadsLocalFileFirst = isFile || isHttp,
            FallbackToRemoteOnInitialFailure = isHttp,
            WritesCacheOnRemoteUpdate = isHttp,
            WatchesFileChanges = isFile,
            StartsPollingLoop = isHttp && interval > 0,
            UsesBackoffRetry = isHttp && interval > 0,
            MinBackoffSeconds = minBackoff,
            MaxBackoffSeconds = isHttp ? interval : 0,
        };
    }

    private static PathSafetyPlanConfig CreatePathSafetyPlan(string originalPath, string resolvedPath, bool requiresCheck)
        => new()
        {
            RequiresSafePathCheck = requiresCheck,
            RejectsAbsolutePathOutsideSafeRoots = requiresCheck,
            HomeRootPlaceholder = "${mihira.home}",
            AllowedRootPlaceholders = ["${mihira.home}", "${SAFE_PATHS[*]}"],
            OriginalPath = originalPath,
            ResolvedPath = resolvedPath,
        };

    private static ProxyProviderHealthCheckConfig ParseHealthCheck(Dictionary<string, object?> mapping)
    {
        var expectedStatus = GetOptionalString(mapping, "expected-status") ?? string.Empty;
        return new ProxyProviderHealthCheckConfig
        {
            Enable = GetOptionalBool(mapping, "enable") ?? false,
            Url = GetOptionalString(mapping, "url") ?? string.Empty,
            IntervalSeconds = GetOptionalInt(mapping, "interval") ?? 0,
            Timeout = GetOptionalInt(mapping, "timeout") ?? 0,
            Lazy = GetOptionalBool(mapping, "lazy") ?? true,
            ExpectedStatus = expectedStatus,
            ExpectedStatusPlan = ParseExpectedStatusPlan(expectedStatus, "CONFIG_PROXY_PROVIDER_EXPECTED_STATUS_INVALID"),
        };
    }

    private static ProxyRegexPlan? CreateRegexPlan(string? raw, IReadOnlyList<string> expressions)
    {
        var normalized = raw?.Trim() ?? string.Empty;
        return string.IsNullOrWhiteSpace(normalized)
            ? null
            : new ProxyRegexPlan
            {
                Raw = normalized,
                Expressions = expressions,
            };
    }

    private static ProxyExcludeTypePlan? CreateExcludeTypePlan(string raw, IReadOnlyList<string> types)
    {
        var normalized = raw.Trim();
        return string.IsNullOrWhiteSpace(normalized)
            ? null
            : new ProxyExcludeTypePlan
            {
                Raw = normalized,
                Types = types,
            };
    }

    private static HttpStatusExpectationPlan? ParseExpectedStatusPlan(string? raw, string errorCode)
    {
        var normalized = raw?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return null;
        }

        if (string.Equals(normalized, "*", StringComparison.Ordinal))
        {
            return new HttpStatusExpectationPlan
            {
                Raw = normalized,
                Kind = HttpStatusExpectationKind.Any,
            };
        }

        if (int.TryParse(normalized, out var statusCode) && statusCode is >= 100 and <= 599)
        {
            return new HttpStatusExpectationPlan
            {
                Raw = normalized,
                Kind = HttpStatusExpectationKind.Single,
                StartStatusCode = statusCode,
                EndStatusCode = statusCode,
            };
        }

        var parts = normalized.Split('-', 2, StringSplitOptions.TrimEntries);
        if (parts.Length == 2
            && int.TryParse(parts[0], out var start)
            && int.TryParse(parts[1], out var end)
            && start is >= 100 and <= 599
            && end is >= 100 and <= 599
            && start <= end)
        {
            return new HttpStatusExpectationPlan
            {
                Raw = normalized,
                Kind = HttpStatusExpectationKind.Range,
                StartStatusCode = start,
                EndStatusCode = end,
            };
        }

        throw new MihiraConfigException(errorCode, $"invalid expected-status: {normalized}");
    }

    private static IReadOnlyList<string> ParseRegexExpressions(string? expression, string errorCode)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            return [];
        }

        var regexes = expression.Split('`', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var regex in regexes)
        {
            ValidateRegex(regex, errorCode);
        }

        return regexes;
    }

    private static void ValidateRegex(string regex, string errorCode)
    {
        try
        {
            _ = new Regex(regex, RegexOptions.IgnoreCase);
        }
        catch (ArgumentException ex)
        {
            throw new MihiraConfigException(errorCode, $"invalid filter regex: {ex.Message}");
        }
    }

    private static string NormalizeResolvedPath(string path)
    {
        var normalized = path.Replace('\\', '/').TrimStart('/');
        return $"${{mihira.home}}/{normalized}";
    }

    private static void EnsureSafePath(string path)
    {
        // 对齐 Mihomo 的 SafePath 目标：默认只允许 homeDir/SAFE_PATHS 下的子路径。
        // 当前 Config 阶段采用“最小阻断”策略：禁止绝对路径、禁止 ~、禁止出现 ".." 段。
        if (Path.IsPathRooted(path) || path.StartsWith('~'))
        {
            throw new MihiraConfigException("CONFIG_PROXY_PROVIDER_PATH_UNSAFE", $"path is unsafe: {path}");
        }

        var segments = path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Any(s => s == ".."))
        {
            throw new MihiraConfigException("CONFIG_PROXY_PROVIDER_PATH_UNSAFE", $"path is unsafe: {path}");
        }
    }

    private static IReadOnlyList<string> ParseExcludeTypes(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        return raw
            .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }

    private static void ValidateDialerProxies(IReadOnlyDictionary<string, ProxyDefinitionConfig> definitions)
    {
        var graph = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, definition) in definitions)
        {
            if (string.IsNullOrWhiteSpace(definition.DialerProxy))
            {
                continue;
            }

            if (!definitions.ContainsKey(definition.DialerProxy))
            {
                throw new MihiraConfigException(
                    "CONFIG_PROXY_DIALER_NOT_FOUND",
                    $"proxy [{name}] dialer-proxy [{definition.DialerProxy}] not found");
            }

            graph[name] = definition.DialerProxy;
        }

        foreach (var name in graph.Keys)
        {
            if (HasDialerCycle(name, graph, new HashSet<string>(StringComparer.OrdinalIgnoreCase), []))
            {
                throw new MihiraConfigException(
                    "CONFIG_PROXY_DIALER_CYCLE",
                    $"proxy [{name}] has circular dialer-proxy dependency");
            }
        }
    }

    private static bool HasDialerCycle(
        string current,
        IReadOnlyDictionary<string, string> graph,
        ISet<string> visited,
        IReadOnlyList<string> path)
    {
        if (path.Contains(current, StringComparer.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!visited.Add(current))
        {
            return false;
        }

        if (graph.TryGetValue(current, out var next))
        {
            var newPath = path.Concat([current]).ToList();
            return HasDialerCycle(next, graph, visited, newPath);
        }

        return false;
    }

    private static string GetRequiredString(Dictionary<string, object?> mapping, string key, string errorMessage)
    {
        var value = GetOptionalString(mapping, key);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new MihiraConfigException("CONFIG_FIELD_REQUIRED", errorMessage);
        }

        return value;
    }

    private static string? GetOptionalString(IReadOnlyDictionary<string, object?> mapping, string key)
    {
        if (!mapping.TryGetValue(key, out var value) || value is null)
        {
            return null;
        }

        return Convert.ToString(value);
    }

    private static int? GetOptionalInt(IReadOnlyDictionary<string, object?> mapping, string key)
    {
        if (!mapping.TryGetValue(key, out var value) || value is null)
        {
            return null;
        }

        return value switch
        {
            int i => i,
            long l => (int)l,
            double d => (int)d,
            string s when int.TryParse(s, out var i) => i,
            _ => null,
        };
    }

    private static long? GetOptionalLong(IReadOnlyDictionary<string, object?> mapping, string key)
    {
        if (!mapping.TryGetValue(key, out var value) || value is null)
        {
            return null;
        }

        return value switch
        {
            long l => l,
            int i => i,
            double d => (long)d,
            string s when long.TryParse(s, out var i) => i,
            _ => null,
        };
    }

    private static bool? GetOptionalBool(IReadOnlyDictionary<string, object?> mapping, string key)
    {
        if (!mapping.TryGetValue(key, out var value) || value is null)
        {
            return null;
        }

        return value switch
        {
            bool b => b,
            string s when bool.TryParse(s, out var b) => b,
            long l => l != 0,
            int i => i != 0,
            _ => null,
        };
    }

    private static IReadOnlyList<IReadOnlyDictionary<string, object?>> GetObjectList(IReadOnlyDictionary<string, object?> mapping, string key)
    {
        if (!mapping.TryGetValue(key, out var value) || value is not IEnumerable<object> items)
        {
            return [];
        }

        return items
            .Select(item => item as IReadOnlyDictionary<string, object?> ?? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase))
            .ToList();
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> GetHeaderMap(IReadOnlyDictionary<string, object?> mapping, string key)
    {
        if (!mapping.TryGetValue(key, out var value) || value is not Dictionary<string, object?> headers)
        {
            return new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        }

        return headers.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<string>)ToStringList(pair.Value),
            StringComparer.OrdinalIgnoreCase);
    }

    private static List<string> ToStringList(object? value)
        => value switch
        {
            null => [],
            IEnumerable<object> arr => arr.Select(x => Convert.ToString(x) ?? string.Empty).ToList(),
            IEnumerable<string> arr => arr.ToList(),
            string single => [single],
            _ => [Convert.ToString(value) ?? string.Empty],
        };

    private static Dictionary<string, object?> CloneDictionary(IReadOnlyDictionary<string, object?> source)
        => source.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);

    private sealed class GroupCommonOption
    {
        public required string Name { get; init; }
        public required string Type { get; set; }
        public required List<string> Proxies { get; set; }
        public required List<string> Use { get; set; }
        public required string Url { get; set; }
        public required int Interval { get; set; }
        public required int TestTimeout { get; set; }
        public required int MaxFailedTimes { get; set; }
        public required bool Lazy { get; set; }
        public required bool DisableUdp { get; set; }
        public required string Filter { get; set; }
        public required string ExcludeFilter { get; set; }
        public required string ExcludeType { get; set; }
        public required string ExpectedStatus { get; set; }
        public required bool IncludeAll { get; set; }
        public required bool IncludeAllProxies { get; set; }
        public required bool IncludeAllProviders { get; set; }
        public required bool Hidden { get; set; }
        public required string Icon { get; set; }
    }

    private sealed class GraphNode
    {
        public int Indegree { get; set; }
        public int Topo { get; set; }
        public Dictionary<string, object?>? Data { get; set; }
        public int Outdegree { get; set; }
        public GroupCommonOption? Option { get; set; }
        public List<string>? From { get; set; }
    }
}
