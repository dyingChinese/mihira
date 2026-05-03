using Mihira.Config.Exceptions;
using Mihira.Config.Models.Raw;
using Mihira.Config.Models.Runtime;

namespace Mihira.Config.Compatibility;

/// <summary>
/// 迁移自 Mihomo `parseRuleProviders` / `parseSubRules` / `parseRules` 的 Config 阶段规则目录构建器。
/// <para>
/// 当前阶段负责：
/// provider schema 元信息解析、规则字符串解析、目标存在性校验、
/// 子规则循环依赖校验、rule-set provider 存在性校验、顶层规则包装标记。
/// </para>
/// </summary>
internal static class MihomoRuleCatalogParser
{
    public static RuleCatalogConfig Parse(
        MihomoRawConfig raw,
        ProxyCatalogConfig proxies)
    {
        var providers = ParseRuleProviders(raw.RuleProviders);
        var subRules = ParseSubRules(raw.SubRules, proxies, providers);
        var topLevelRules = ParseRules(raw.Rules, proxies, providers, subRules, "rules", true);

        return new RuleCatalogConfig
        {
            Providers = providers,
            SubRules = subRules,
            TopLevelRules = topLevelRules,
        };
    }

    private static IReadOnlyDictionary<string, RuleProviderDefinitionConfig> ParseRuleProviders(
        IReadOnlyDictionary<string, Dictionary<string, object?>> rawProviders)
    {
        var result = new Dictionary<string, RuleProviderDefinitionConfig>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, mapping) in rawProviders)
        {
            var type = GetRequiredString(mapping, "type", $"rule-provider[{name}] missing type");
            var behavior = GetRequiredString(mapping, "behavior", $"rule-provider[{name}] missing behavior");
            var format = GetOptionalString(mapping, "format") ?? string.Empty; // Mihomo: "" -> yaml

            // 对齐 Mihomo constant/provider.ParseBehavior / ParseRuleFormat：大小写敏感（只接受小写）
            if (!IsSupportedBehaviorStrict(behavior))
            {
                throw new MihiraConfigException("CONFIG_RULE_PROVIDER_BEHAVIOR_UNSUPPORTED", $"unsupported behavior type: {behavior}");
            }

            if (!IsSupportedFormatStrict(format))
            {
                throw new MihiraConfigException("CONFIG_RULE_PROVIDER_FORMAT_UNSUPPORTED", $"unsupported format type: {format}");
            }

            if (!IsSupportedProviderTypeStrict(type))
            {
                throw new MihiraConfigException("CONFIG_RULE_PROVIDER_TYPE_UNSUPPORTED", $"unsupported vehicle type: {type}");
            }

            var path = GetOptionalString(mapping, "path") ?? string.Empty;
            var url = GetOptionalString(mapping, "url") ?? string.Empty;
            var proxy = GetOptionalString(mapping, "proxy") ?? string.Empty;
            var interval = GetOptionalInt(mapping, "interval") ?? 0;
            var sizeLimit = GetOptionalLong(mapping, "size-limit") ?? 0;
            var payload = GetStringList(mapping, "payload").ToList();
            var header = GetHeaderMap(mapping, "header");
            var fetchPlan = BuildRuleProviderFetchPlan(type, path, url, proxy, interval, sizeLimit, payload.Count > 0);
            var behaviorPlan = CreateBehaviorPlan(behavior);
            var sourcePlan = CreateProviderSourcePlan(type, path, url, payload);
            var headerPlan = CreateHeaderPlan(header);

            result[name] = new RuleProviderDefinitionConfig
            {
                Name = name,
                Type = type,
                Behavior = behavior,
                BehaviorPlan = behaviorPlan,
                Format = string.IsNullOrWhiteSpace(format) ? "yaml" : format,
                Path = path,
                Url = url,
                Proxy = proxy,
                IntervalSeconds = interval,
                SizeLimit = sizeLimit,
                Payload = payload,
                SourcePlan = sourcePlan,
                Header = header,
                HeaderPlan = headerPlan,
                FetchPlan = fetchPlan,
                RawMapping = CloneDictionary(mapping),
            };
        }

        return result;
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<ParsedRuleConfig>> ParseSubRules(
        IReadOnlyDictionary<string, List<string>> rawSubRules,
        ProxyCatalogConfig proxies,
        IReadOnlyDictionary<string, RuleProviderDefinitionConfig> providers)
    {
        var subRules = new Dictionary<string, IReadOnlyList<ParsedRuleConfig>>(StringComparer.OrdinalIgnoreCase);

        foreach (var name in rawSubRules.Keys)
        {
            subRules[name] = Array.Empty<ParsedRuleConfig>();
        }

        foreach (var (name, rawRules) in rawSubRules)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new MihiraConfigException("CONFIG_SUBRULE_NAME_EMPTY", "sub-rule name is empty");
            }

            var parsed = ParseRules(rawRules, proxies, providers, subRules, $"sub-rules[{name}]", false);
            subRules[name] = parsed;
        }

        VerifySubRuleCircularReferences(subRules);
        return subRules;
    }

    private static IReadOnlyList<ParsedRuleConfig> ParseRules(
        IReadOnlyList<string> rulesConfig,
        ProxyCatalogConfig proxies,
        IReadOnlyDictionary<string, RuleProviderDefinitionConfig> providers,
        IReadOnlyDictionary<string, IReadOnlyList<ParsedRuleConfig>> subRules,
        string formatScope,
        bool wrapTopLevelRules)
    {
        var rules = new List<ParsedRuleConfig>();
        for (var idx = 0; idx < rulesConfig.Count; idx++)
        {
            var line = rulesConfig[idx];
            var parsed = MihomoRuleParser.ParseRulePayload(line, true, idx, formatScope);
            if (string.IsNullOrWhiteSpace(parsed.Target))
            {
                throw new MihiraConfigException(
                    "CONFIG_RULE_FORMAT_INVALID",
                    $"{formatScope}[{idx}] [{line}] error: format invalid");
            }

            if (!proxies.Definitions.ContainsKey(parsed.Target))
            {
                if (!string.Equals(parsed.Type, "SUB-RULE", StringComparison.Ordinal))
                {
                    throw new MihiraConfigException(
                        "CONFIG_RULE_PROXY_NOT_FOUND",
                        $"{formatScope}[{idx}] [{line}] error: proxy [{parsed.Target}] not found");
                }

                if (!subRules.ContainsKey(parsed.Target))
                {
                    throw new MihiraConfigException(
                        "CONFIG_SUBRULE_NOT_FOUND",
                        $"{formatScope}[{idx}] [{line}] error: sub-rule [{parsed.Target}] not found");
                }
            }

            var referencedProviders = MihomoRuleParser.InferProviderNames(parsed);
            foreach (var providerName in referencedProviders)
            {
                if (!providers.ContainsKey(providerName))
                {
                    throw new MihiraConfigException(
                        "CONFIG_RULE_PROVIDER_NOT_FOUND",
                        $"{formatScope}[{idx}] [{line}] error: rule set [{providerName}] not found");
                }
            }

            rules.Add(new ParsedRuleConfig
            {
                RawText = parsed.RawText,
                Index = parsed.Index,
                FormatScope = parsed.FormatScope,
                Type = parsed.Type,
                Payload = parsed.Payload,
                Target = parsed.Target,
                Parameters = parsed.Parameters.ToList(),
                TargetKind = string.Equals(parsed.Type, "SUB-RULE", StringComparison.Ordinal) ? "sub-rule" : "proxy",
                ReferencedRuleProviders = referencedProviders.ToList(),
                IsTopLevelWrapped = wrapTopLevelRules,
            });
        }

        return rules;
    }

    private static void VerifySubRuleCircularReferences(
        IReadOnlyDictionary<string, IReadOnlyList<ParsedRuleConfig>> subRules)
    {
        foreach (var name in subRules.Keys)
        {
            VerifySubRuleCircularReferences(name, subRules, []);
        }
    }

    private static void VerifySubRuleCircularReferences(
        string current,
        IReadOnlyDictionary<string, IReadOnlyList<ParsedRuleConfig>> subRules,
        IReadOnlyList<string> path)
    {
        var nextPath = path.Concat([current]).ToList();
        var rules = subRules[current];
        for (var i = 0; i < rules.Count; i++)
        {
            var rule = rules[i];
            if (!string.Equals(rule.Type, "SUB-RULE", StringComparison.Ordinal))
            {
                continue;
            }

            if (!subRules.ContainsKey(rule.Target))
            {
                throw new MihiraConfigException(
                    "CONFIG_SUBRULE_NOT_FOUND",
                    $"sub-rule[{i}:{current}] error: [{rule.Target}] not found");
            }

            if (nextPath.Contains(rule.Target, StringComparer.Ordinal))
            {
                var cycle = string.Join("->", nextPath.Concat([rule.Target]));
                throw new MihiraConfigException(
                    "CONFIG_SUBRULE_CIRCULAR_REFERENCE",
                    $"sub-rule error: circular references [{cycle}]");
            }

            VerifySubRuleCircularReferences(rule.Target, subRules, nextPath);
        }
    }

    private static bool IsSupportedProviderTypeStrict(string type)
        => type is "file" or "http" or "inline";

    private static bool IsSupportedBehaviorStrict(string behavior)
        => behavior is "domain" or "ipcidr" or "classical";

    private static bool IsSupportedFormatStrict(string format)
        => format is "" or "yaml" or "text" or "mrs";

    private static RuleProviderBehaviorPlan CreateBehaviorPlan(string behavior)
        => new()
        {
            Raw = behavior,
            Kind = behavior switch
            {
                "domain" => RuleProviderBehaviorKind.Domain,
                "ipcidr" => RuleProviderBehaviorKind.IpCidr,
                "classical" => RuleProviderBehaviorKind.Classical,
                _ => throw new MihiraConfigException("CONFIG_RULE_PROVIDER_BEHAVIOR_UNSUPPORTED", $"unsupported behavior type: {behavior}"),
            },
        };

    private static ProviderSourcePlan CreateProviderSourcePlan(
        string type,
        string path,
        string url,
        IReadOnlyList<string> payload)
        => new()
        {
            VehicleType = type,
            UsesLocalPath = type == "file",
            UsesRemoteUrl = type == "http",
            UsesInlinePayload = type == "inline" || payload.Count > 0,
            Path = string.IsNullOrWhiteSpace(path) ? null : path,
            Url = string.IsNullOrWhiteSpace(url) ? null : url,
        };

    private static ProviderHeaderPlan? CreateHeaderPlan(IReadOnlyDictionary<string, IReadOnlyList<string>> header)
    {
        return header.Count == 0
            ? null
            : new ProviderHeaderPlan
            {
                EntryCount = header.Count,
                HeaderNames = header.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
            };
    }

    private static RuleProviderFetchPlanConfig BuildRuleProviderFetchPlan(
        string type,
        string path,
        string url,
        string proxy,
        int intervalSeconds,
        long sizeLimit,
        bool hasFallbackPayload)
    {
        // 对齐 Mihomo：file/http 使用 fetcher；inline 直接返回 provider（无 vehicle）
        if (type == "inline")
        {
            return new RuleProviderFetchPlanConfig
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
                PathSafety = CreatePathSafetyPlan(string.Empty, string.Empty, false),
            };
        }

        if (type == "file")
        {
            var resolvedPath = NormalizeResolvedPath(path);
            EnsureSafePath(path);
            return new RuleProviderFetchPlanConfig
            {
                VehicleType = "file",
                SupportsUpdate = true,
                UsesRemoteSource = false,
                UsesInlinePayload = false,
                UsesFallbackPayload = hasFallbackPayload,
                ResolvedPath = resolvedPath,
                SourceUrl = string.Empty,
                RefreshIntervalSeconds = intervalSeconds,
                DownloadProxy = string.Empty,
                SizeLimit = sizeLimit,
                Lifecycle = BuildLifecyclePlan(type, intervalSeconds),
                PathSafety = CreatePathSafetyPlan(path, resolvedPath, true),
            };
        }

        // http
        var resolvedPath = path;
        if (string.IsNullOrWhiteSpace(resolvedPath))
        {
            // 对齐 Mihomo：默认使用 URL hash 生成缓存路径（这里只做确定性表达，不触及真实文件系统）
            resolvedPath = $"rules/{ComputeStableHash(url)}.cache";
        }
        else
        {
            EnsureSafePath(resolvedPath);
        }

        return new RuleProviderFetchPlanConfig
        {
            VehicleType = "http",
            SupportsUpdate = true,
            UsesRemoteSource = true,
            UsesInlinePayload = false,
            UsesFallbackPayload = hasFallbackPayload,
            ResolvedPath = resolvedPath,
            SourceUrl = url,
            RefreshIntervalSeconds = intervalSeconds,
            DownloadProxy = proxy,
            SizeLimit = sizeLimit,
            Lifecycle = BuildLifecyclePlan(type, intervalSeconds),
            PathSafety = CreatePathSafetyPlan(path, NormalizeResolvedPath(resolvedPath), true),
        };
    }

    private static string ComputeStableHash(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "empty";
        }

        using var sha = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(text);
        var hash = sha.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant()[..16];
    }

    private static void EnsureSafePath(string path)
    {
        // Mihomo 使用 C.Path.IsSafePath 做更强约束。此处在 Config 阶段做最小安全检查：
        // - 禁止绝对路径
        // - 禁止出现 ".." 路径段
        // - 禁止以 "~" 开头
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new MihiraConfigException("CONFIG_RULE_PROVIDER_PATH_EMPTY", "rule-provider path is empty");
        }

        if (Path.IsPathRooted(path) || path.StartsWith('~'))
        {
            throw new MihiraConfigException("CONFIG_RULE_PROVIDER_PATH_UNSAFE", $"path is unsafe: {path}");
        }

        var segments = path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Any(s => s == ".."))
        {
            throw new MihiraConfigException("CONFIG_RULE_PROVIDER_PATH_UNSAFE", $"path is unsafe: {path}");
        }
    }

    private static ProviderLifecyclePlanConfig BuildLifecyclePlan(string type, int interval)
    {
        var isFile = type == "file";
        var isHttp = type == "http";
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

    private static string NormalizeResolvedPath(string path)
    {
        var normalized = path.Replace('\\', '/').TrimStart('/');
        return $"${{mihira.home}}/{normalized}";
    }

    private static string GetRequiredString(IReadOnlyDictionary<string, object?> mapping, string key, string message)
    {
        var value = GetOptionalString(mapping, key);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new MihiraConfigException("CONFIG_FIELD_REQUIRED", message);
        }

        return value;
    }

    private static string? GetOptionalString(IReadOnlyDictionary<string, object?> mapping, string key)
        => mapping.TryGetValue(key, out var value) ? Convert.ToString(value) : null;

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

    private static IReadOnlyList<string> GetStringList(IReadOnlyDictionary<string, object?> mapping, string key)
    {
        if (!mapping.TryGetValue(key, out var value) || value is null)
        {
            return [];
        }

        return value switch
        {
            IEnumerable<object> arr => arr.Select(x => Convert.ToString(x) ?? string.Empty).ToList(),
            IEnumerable<string> arr => arr.ToList(),
            string single => [single],
            _ => [Convert.ToString(value) ?? string.Empty],
        };
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> GetHeaderMap(IReadOnlyDictionary<string, object?> mapping, string key)
    {
        if (!mapping.TryGetValue(key, out var value) || value is not Dictionary<string, object?> headers)
        {
            return new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        }

        return headers.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<string>)GetStringList(headers, pair.Key),
            StringComparer.OrdinalIgnoreCase);
    }

    private static Dictionary<string, object?> CloneDictionary(IReadOnlyDictionary<string, object?> source)
        => source.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);
}
