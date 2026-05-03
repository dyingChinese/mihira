# Mihira 迁移进度

## 当前阶段

按你指定顺序推进：

1. `Config` 已进入完成边界
2. `Rules` 已进入完成边界
3. `Network` 已进入完成边界
4. `Protocols` 已进入完成边界

基线固定：

- Mihomo 仓库：`MetaCubeX/mihomo`
- 分支：`Meta`
- 提交：`a84724665eb7f989809abe463c05f5723bd24975`

## Config 已落地

已在 `Mihira.Config` 中完成第一批 1:1 迁移骨架：

- `RawConfig` 对应的 C# 原始模型
- `DefaultRawConfig()` 对应的默认值注入
- YAML / JSON → 统一规范化对象树解析
- 规范化对象树 → 默认 Raw 模型覆盖
- `ParseRawConfig` 的阶段化映射骨架
- DNS `parsePureDNSServer` / `parseNameServer` 的 C# 兼容实现
- `parseGeneral / parseController / parseExperimental / parseIPTables / parseNTP / parseProfile / parseTLS / parseDNS / parseTun / parseTuicServer / parseSniffer / parseAuthentication` 对应的首批 C# 运行时映射
- `IConfigProvider` 的内存快照实现

本轮新增：

- `parseHosts` 的首版 C# 兼容实现
  - 自动注入 `localhost -> 127.0.0.1`
  - 支持 `lan` 展开
  - 域名别名循环检测
- DNS 输入语义结构化
  - `fake-ip-filter` -> `DnsMatcherPlan`
  - `fallback-filter.domain` -> `DnsMatcherPlan`
  - `fallback-filter.ipcidr` -> `DnsIpCidrPlan`
  - `nameserver-policy` matcher -> `DnsMatcherPlan`
- `parseProxies` 的首版“结构性语义”迁移
  - 内建代理注入：`DIRECT / REJECT / REJECT-DROP / COMPATIBLE / PASS`
  - 代理/组重复名检查
  - `ProxyGroup` DAG 拓扑排序与环检测
  - provider 保留名 `default` 校验
  - `GLOBAL` 缺失时自动补全
  - `dialer-proxy` 存在性与循环依赖检测
- `parseRuleProviders / parseSubRules / parseRules` 的首版 Config 阶段迁移
  - `rule-provider` 元信息解析（type / behavior / format / path / url / payload / header）
  - rule-provider fetch/update 计划（vehicle/source/path/url/interval/proxy/size-limit，http 默认 hash 路径）
  - lifecycle 计划（Initial 本地优先、remote fallback、file watcher、http polling、backoff）
  - 路径安全计划（`${mihira.home}` / `${SAFE_PATHS[*]}` 约束占位）
  - behavior/format 严格按 Mihomo 规则（大小写敏感）
  - 规则字符串 `tp / payload / target / params` 解析
  - 顶层规则 target 代理存在性校验
  - `SUB-RULE` 引用存在性校验
  - `SUB-RULE` 循环依赖检测
  - `RULE-SET` provider 存在性校验
  - 顶层规则“已包装”标记
- 针对 `hosts` / `dialer-proxy` 的 .NET 测试骨架
- 针对 `sub-rules` / `rule-set` 引用校验的 .NET 测试骨架
- `parseListeners` 的首版 Config 阶段迁移
  - `listeners` 条目字段存在性校验（name/type）
  - listener 名称去重校验
  - 保留原始 mapping（后续 Network/Host 继续 1:1 解码为真实监听器）
- `parseProxies` 新增 provider/group 运行时目录语义
  - proxy-provider 解析：type/path/url/proxy/interval/filter/exclude-filter/exclude-type/dialer-proxy/size-limit/payload/health-check/override/header
  - proxy-group 解析：include-all/include-all-proxies/include-all-providers/use/proxies/url/interval/timeout/lazy/filter/expected-status/hidden/icon
  - group 级 `effectiveUrl` / `effectiveInterval` / `effectiveUseProviders` / `effectiveProxies`
  - 默认探测地址 `https://www.gstatic.com/generate_204`
  - provider health-check URL 回填到 group
  - filter / exclude-filter regex 预校验
  - override 结构化计划（tfo/mptcp/udp/dialer-proxy/interface-name/routing-mark/ip-version/additional-prefix/additional-suffix/proxy-name rewrite）
  - provider fetch/update 计划（vehicle/source/path/url/interval/proxy/size-limit）
  - provider lifecycle 计划（Initial/Update/polling/backoff/file watcher）
  - provider parse pipeline 计划（exclude-type、exclude-filter、filter、dialer-proxy 注入、override）
  - provider/group 输入语义结构化
    - `filter` / `exclude-filter` -> `ProxyRegexPlan`
    - `exclude-type` -> `ProxyExcludeTypePlan`
    - `expected-status` -> `HttpStatusExpectationPlan`
  - rule-provider 输入语义结构化
    - `behavior` -> `RuleProviderBehaviorPlan`
    - source(local/remote/inline) -> `ProviderSourcePlan`
    - request headers -> `ProviderHeaderPlan`
  - reload 前置输入边界
    - `DeferredConfigCollections` 保留原始 deferred 集合
    - `DeferredConfigPlan` 标记各集合的 rebuild stage（ConfigOnly / Rules / Network / Protocols）
- 针对 `include-all-proxies` / provider health-check URL 回填的 .NET 测试骨架
 - 针对无效 regex / provider override plan 保留的 .NET 测试骨架
 - 针对 provider lifecycle / unsafe path 的 .NET 测试骨架

## Config 尚未完成

以下内容仍需继续补齐，完成后才进入 `Rules`：

- `parseProxies` 中 provider/group 的运行时行为细节对齐
  - `exclude-filter` / `exclude-type` / override 仍停留在 Config 目录层，尚未真正应用到 provider 载入后的代理实体
  - `compatible provider` / provider fetch-update 的真实执行器尚未接入
- `parseRules` 的真实 Rule 对象构建与行为语义对齐
  - 各 RuleType 的运行时对象
  - top-level wrapper 行为
  - provider 行为绑定（classical/domain/ipcidr）
- `parseRuleProviders` 的真实 Vehicle / Fetcher / Strategy 行为对齐
- `temporaryUpdateGeneral` 对 geodata / rules 解析前置状态的等价实现
- `verifyIP6()` 的跨平台实现
- `fake-ip` 池、fallback filter、policy matcher 的完整行为对齐
- 配置热重载文件监听与原子切换
- 以 Mihomo 实际配置样本做逐项回归测试

## 当前文件落点

- `src/Mihira.Config/Models/Raw/`
- `src/Mihira.Config/Models/Runtime/`
- `src/Mihira.Config/Parsing/`
- `src/Mihira.Config/Compatibility/`
- `src/Mihira.Config/Loaders/`
- `src/Mihira.Config/Providers/`
- `docs/Config-Completion-Boundary.md`
- `docs/Host-Control-Plane-Completion-Boundary.md`

## 下一步

1. `Plan 1` Host/control-plane 进入收口完成边界，参考 `docs/Host-Control-Plane-Completion-Boundary.md`
2. `Plan 2` Config 进入完成边界，参考 `docs/Config-Completion-Boundary.md`
3. `Plan 3` Rules 进入完成边界，参考 `docs/Rules-Completion-Boundary.md`
4. `Plan 4` Network 进入完成边界，参考 `docs/Network-Completion-Boundary.md`

## Rules 进展

已开始的 Rules 工作：

- `RuleKind`：对齐 Mihomo `constant.RuleType`
- `RuleNode / RuleRuntimeCatalog`
- `RuleProviderRuntimeCatalog`
  - provider strategy plan：`domain / ipcidr / classical`
  - provider binding plan：inline / fetcher / update callback / rebuild strategy
  - classical strategy 限制：`MATCH / RULE-SET / SUB-RULE`
  - provider payload 预编译：
    - `domain` -> normalized domain entries
    - `ipcidr` -> normalized CIDR entries
    - `classical` -> prebuilt `RuleNode` 列表
  - `RULE-SET,src` 对 `ipcidr` provider 的 source-scope 执行一致性
  - classical provider 逻辑 payload（`AND/OR/NOT`）预编译后直接参与 engine 执行
  - `IP-SUFFIX / SRC-IP-SUFFIX` 的 builder/engine 语义对齐
  - `IP-CIDR6` 从 catalog 到 engine 的 IPv6 匹配链路测试
  - classical provider 对递归逻辑 payload 的 unsupported kind 约束（避免 `RULE-SET` 等被嵌套绕过）
  - 地址类规则 payload 前置校验补强：`IP-ASN` / `GEOIP` / `GEOSITE`
  - 域名类 / 进程类规则空 payload 前置拒绝：`DOMAIN*` / `PROCESS-*`
  - regex 规则空 payload 前置拒绝：`DOMAIN-REGEX` / `PROCESS-*-REGEX`
  - 逻辑规则 child-count 约束补强：`NOT=1`，`AND/OR>=2`，`SUB-RULE=1`
- `MihomoRuleRuntimeCatalogBuilder`
  - `RULE-SET` 参数映射（`src` / `no-resolve`）
  - `AND / OR / NOT / SUB-RULE` 递归子节点构建
  - 原子规则语义注解与类型化节点
    - source/no-resolve
    - geodata/mmdb/process-lookup 依赖声明
    - regex/wildcard/range payload 标记
    - 部分 payload 标准化（如 GEOIP / NETWORK / IN-TYPE）
    - 类型化节点：`AddressRuleNode` / `ProcessRuleNode` / `RangeRuleNode` / `InboundRuleNode` / `NetworkRuleNode`
  - 当前已补的独立校验：
    - regex 规则
    - port / DSCP / UID
    - IP prefix
    - `IN-NAME` / `IN-TYPE` / `IN-USER`
  - 优先复用 `Config` 提供的 `RuleProviderBehaviorPlan`
- `RuleWrapperState`
  - hit/miss 统计
  - disabled 开关
  - scope / scopeName / order
  - last selected outbound / trace / policy 元数据
- `RuleWrapperCatalog`
  - top-level / sub-rules 批量包装

## Network 进展

已开始的 Network 工作：

- `NetworkRuntimeCatalog`
- `ListenerRuntimeCatalog`
- `TunnelRuntimeCatalog`
- `DispatchRuntimeCatalog`
- `NetworkLifecycleCatalog`
- `MihomoNetworkRuntimeCatalogBuilder`
  - 接收 `MihomoConfigModel + RuleRuntimeCatalog + RuleWrapperCatalog`
  - 桥接 listener / tunnel / dispatch 三类输入
  - listener recreate plan
  - listener runtime state（active count / bind / allow-lan / reload generation）
  - inbound listen plan（preResolve / TFO / MPTCP / listen / listen-packet）
  - tunnel listener plan（TCP/UDP tunnel / target 校验 / special proxy 注入 / inbound context 包装）
  - tunnel status / mode / update plan
  - tunnel runtime state（status / mode / reload generation / hot-swap counters）
  - network hot reload lifecycle plan
  - tunnel queue / callback / ingress plan
  - dispatch execution plan
  - dependency catalog：NAT / DNS dialer / process lookup / sniffer dispatcher
- `DefaultNetworkDispatcher`
  - outbound / group / dialer-proxy chain dispatch
  - protocol connect / forward / failure cleanup
  - trace / attributes 贯通
- `RuleDrivenNetworkDispatcher`
  - rule -> outbound 决策桥接
  - trace / attributes 合并透传
- `NetworkDispatchState`
  - dispatch/completed/failed/cancelled 计数
  - last trace/source/destination/outbound/protocol/group/error 元数据

## 下一步

1. 基于 `docs/Network-Completion-Boundary.md` 继续深化 `Network`
2. 优先收口 dispatch/runtime contract、listener/tunnel state 与 hot reload 组合边界
3. 再进入 `Protocols` 收口

## Protocols 进展

已开始的 Protocols 工作：

- `ProtocolRuntimeCatalog`
- `OutboundProtocolNode`
- `ProtocolGroupNode`
- `ProtocolSelectionPlan`
- `ProtocolInstantiationPlan`
- `MihomoProtocolRuntimeCatalogBuilder`
  - `ProxyCatalog` → outbound protocol 目录
  - group 目录桥接
  - `ProtocolDescriptor` 桥接
  - built-in / group / dialer-proxy chain 计划表达
- `ProtocolFactoryRegistry`
- `ProtocolOutboundSelector`
  - concrete outbound 解析
  - group outbound 解析
  - dialer chain 解析
- outbound 类型化节点
  - `BuiltinProtocolNode`
  - `RemoteEndpointProtocolNode`
- `ProtocolConnectContextBridge`
- `ProtocolConnectResult`
- `IProtocolForwarder / ProtocolForwardContext`
- `RemoteEndpointProtocolPlan`
  - remote host/port
  - UDP associate
  - auth / TLS-like handshake 计划
- 协议语义分类
  - `ProtocolFamily`
  - `ProtocolTransportKind`
  - `ProtocolAuthenticationKind`
  - `ProtocolSecurityKind`
- 真实执行层起步
  - `DirectProxyProtocol`
  - `Socks5ProxyProtocol`
  - `HttpConnectProxyProtocol`
  - `DefaultProtocolFactory`
  - `BidirectionalStreamForwarder`
  - `DefaultNetworkDispatcher`
  - `DefaultRuleEngine`
  - `RuleDrivenNetworkDispatcher`
  - `DispatchRequest.SelectedOutboundName`
  - `Network -> Protocols` 最小 dispatch 闭环
  - `dialer-proxy chain` 递归 connector
  - `Rules -> Network -> Protocols` 最小真实闭环
  - 逻辑规则执行：`AND / OR / NOT / SUB-RULE`
  - `RULE-SET` 最小执行：`domain / classical`
  - 常见规则最小执行：`DOMAIN-KEYWORD / DOMAIN-REGEX / DOMAIN-WILDCARD / IP-CIDR`
  - `RULE-SET ipcidr` 最小执行
  - 常见规则最小执行：`PROCESS-* / IN-* / GEOIP`
  - 常见规则最小执行：`GEOSITE / ASN / SRC-* / UID / DSCP`
  - `dispatcher / forwarder` 错误传播与 stream 生命周期清理
  - group 选择策略骨架：`select / fallback / url-test / load-balance`
- tracing / attributes 贯通骨架：`Rules -> Network -> Protocols -> Forwarder`
- group 运行期状态与健康占位：
  - `preferred / healthy / latency / last-selected`
  - selection runtime contract：`selection-count / last-strategy / candidate-count / healthy-candidate-count`
  - 运行期事件 schema 标准化：统一事件名与核心 attribute key
  - `IRuntimeEventSink -> IMihiraLogger` 默认桥接：`LoggerRuntimeEventSink`
- `ProtocolFactoryRuntimeState`
  - create/failure count
  - last protocol type/name/error
- `ProtocolForwarderRuntimeState`
  - forward/completed/failed/cancelled count
  - last trace/target/error
  - Host 最小运行时装配骨架：`HostRuntimeBootstrap`
  - Host 配置驱动装配骨架：`MihomoConfigModel -> Rules/Network/Protocols builders -> runtime composition`
  - Host 启动诊断与装配摘要骨架：`HostRuntimeDiagnostics / HostRuntimeSummary`
  - Host 配置加载骨架：`--config/-c -> HostConfigLoader -> MihomoConfigModel -> runtime composition`
  - Host 配置热重载骨架：`HostRuntimeReloadCoordinator / InMemoryConfigProvider / FileSystemWatcher`
  - Host 运行中 composition 切换边界：`HostRuntimeActivation / HostRuntimeSwitchCoordinator`
  - Host runtime phase/state 骨架：`HostRuntimePhase / HostRuntimeStateCoordinator / HostRuntimeStateSnapshot`
  - Host readiness/health 骨架：`HostRuntimeHealthLevel / HostRuntimeHealthSnapshot / CreateHealth(...)`
  - Host diagnostics snapshot 聚合：`HostRuntimeDiagnosticsSnapshot / HostRuntimeConfigMetadataSnapshot`
  - Host diagnostics renderer 骨架：`HostRuntimeDiagnosticsRenderer / HostRuntimeDiagnosticsDocument`
  - Host diagnostics CLI 输出骨架：`--print-diagnostics[-text|-json]`
  - Host diagnostics HTTP endpoint 骨架：`diagnostics / health / readiness` handler + response contract
  - Host diagnostics route mapping / transport adapter：`path + Accept -> endpoint request -> transport response`
  - Host management API surface 骨架：`runtime info / config metadata / module status / reload trigger`
  - Host management route mapping / transport adapter：`/api/runtime /config /modules /reload`
  - Host control-plane composition 骨架：统一 diagnostics + management dispatch/context
  - Host embedded control-plane server skeleton：可嵌入模块生命周期的统一控制面入口
  - Host control-plane listener abstraction：`IHostControlPlaneListener / InMemoryHostControlPlaneListener`
  - Host HTTP control-plane listener skeleton：`method/path/accept -> transport request/response`
  - Host real HTTP binding placeholder：`HostControlPlaneBindingOptions / Resolver / ListenerFactory`
  - Host HTTP server loop placeholder：请求入队 / 后台 dispatch / 响应回写
  - Host real HTTP transport bridge placeholder：`raw request/exchange -> listener -> write-back`
  - Host HTTP outer runtime shell：`socket acceptor placeholder / runtime shell / drain lifecycle`
  - Host real HTTP listener/runtime 接入：`HttpListener acceptor + network module + factory`
  - Host HTTP runtime startup/shutdown hardening：绑定校验、状态快照、错误分类
  - Host HTTP runtime diagnostics integration：并入 host diagnostics / management runtime info
  - Host HTTP runtime readiness/health coupling：HTTP runtime 状态影响 overall health/readiness
  - Host HTTP runtime endpoint exposure：`/health` 与 `/ready` 显式返回 http runtime 状态
  - Host HTTP runtime management surface expansion：`/api/http-runtime[/binding|/restart]`
  - Host HTTP runtime restart lifecycle skeleton：`stop -> recreate acceptor -> start`
  - Host HTTP runtime restart observability/refinement：restart count / timestamps / last result
  - Host HTTP runtime binding mutation skeleton：`binding update -> restart with recreated acceptor`
  - Host HTTP runtime binding mutation observability/rollback：mutation result / rollback state / diagnostics exposure
  - Host control-plane contract stabilization：统一 diagnostics / endpoint / management 的 http runtime document
  - Host control-plane health/readiness stabilization：restart / binding update / rollback reason 对齐
  - Host control-plane route/transport/listener stabilization：query-path normalize + mutation POST 约束
  - 本地最小握手测试

## 下一步

1. 参考 `docs/Migration-Overall-Summary.md` 做整体收束与阶段复盘
2. 补一轮更系统的跨模块回归测试
3. 按风险与收益回头处理已后置的边缘语义收口项
