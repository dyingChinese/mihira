namespace Mihira.Rules.Models;

/// <summary>
/// 对齐 Mihomo `constant.RuleType` 的规则类型枚举。
/// <para>
/// 说明：本枚举用于 Rules 模块内部目录与工厂分发，不直接替代 Mihomo 的运行时匹配实现。
/// </para>
/// </summary>
public enum RuleKind
{
    Domain,
    DomainSuffix,
    DomainKeyword,
    DomainRegex,
    DomainWildcard,
    GeoSite,
    GeoIp,
    SrcGeoIp,
    IpAsn,
    SrcIpAsn,
    IpCidr,
    SrcIpCidr,
    IpSuffix,
    SrcIpSuffix,
    SrcPort,
    DstPort,
    InPort,
    Dscp,
    InUser,
    InName,
    InType,
    ProcessName,
    ProcessPath,
    ProcessNameRegex,
    ProcessPathRegex,
    ProcessNameWildcard,
    ProcessPathWildcard,
    RuleSet,
    Network,
    Uid,
    SubRules,
    Match,
    And,
    Or,
    Not,
}

