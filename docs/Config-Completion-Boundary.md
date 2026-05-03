# Config Completion Boundary

## 目标

本文件用于固定 `Plan 2: Config 完成` 的阶段边界。

这里的“完成”不是指 `Config` 已经实现：

- 真实 provider 执行器
- 真实网络监听器
- 真实协议对象

而是指 `Mihira.Config` 已经完成作为 **后续 Rules / Network / Protocols 模块稳定输入层** 所需的核心工作：

- 统一原始配置入口
- 注入默认值
- 建立结构化运行时目录
- 固定引用关系与结构性校验
- 把关键输入从“裸字符串/原始字段袋子”提升为类型化 plan
- 为 reload / 原子切换提供前置输入边界

## 当前结论

`Mihira.Config` 现在已经形成可稳定供后续模块消费的输入层，核心产物包括：

- `MihomoRawConfig`
- `MihomoConfigModel`
- `MihomoConfigSnapshot`
- `ProxyCatalogConfig`
- `RuleCatalogConfig`
- `ListenerCatalogConfig`
- `DeferredConfigPlan`

后续模块应尽量依赖这些结构化对象与 plan，而不是重新解释原始 YAML / JSON 文本。

## 已稳定的输入层

### 1. 原始配置入口

已稳定的入口流程：

- `DefaultRawConfig` 等价默认值注入
- YAML / JSON 统一解析为规范化对象树
- 规范化对象树覆盖到 `MihomoRawConfig`
- 再映射到 `MihomoConfigModel`

### 2. 已落地的运行时目录

当前已稳定落地的运行时目录：

- `General`
- `Controller`
- `Experimental`
- `IPTables`
- `NTP`
- `Profile`
- `TLS`
- `DNS`
- `Sniffer`
- `Users`
- `Hosts`
- `ProxyCatalog`
- `RuleCatalog`
- `ListenerCatalog`

### 3. 已稳定的结构性校验

当前 Config 阶段已经固定的结构性校验包括：

- 代理 / 组 / 监听器重名校验
- `ProxyGroup` DAG 拓扑排序与环检测
- `dialer-proxy` 存在性与环检测
- `SUB-RULE` 存在性与循环依赖检测
- `RULE-SET` provider 存在性检测
- provider / group regex 输入预校验
- provider 路径安全最小阻断
- `GLOBAL` 自动补全
- 默认探测地址与 provider health-check URL 回填
- group -> provider health-check 注册计划
- DNS matcher / fallback CIDR / expected-status 等输入预校验

## 已稳定的类型化输入 plan

### 1. DNS 输入 plan

当前 DNS 输入已不再只保留原始字符串，还会生成：

- `DnsMatcherPlan`
- `DnsIpCidrPlan`

覆盖范围：

- `fake-ip-filter`
- `fallback-filter.domain`
- `fallback-filter.ipcidr`
- `nameserver-policy`

约定：

- 后续 DNS / Rules / Network 模块不应重复解释这些原始字符串
- 优先消费 Config 提供的 matcher / CIDR plan

### 2. provider / group 输入 plan

当前 proxy-provider / proxy-group 输入已固定以下 plan：

- `ProxyRegexPlan`
- `ProxyExcludeTypePlan`
- `HttpStatusExpectationPlan`

覆盖范围：

- `filter`
- `exclude-filter`
- `exclude-type`
- `expected-status`

约定：

- 后续 provider 加载、health-check、group 选择逻辑应复用这些 plan
- 不再各自重新解析 filter / expected-status 的原始文本

### 3. rule-provider 输入 plan

当前 rule-provider 输入已固定以下 plan：

- `RuleProviderBehaviorPlan`
- `ProviderSourcePlan`
- `ProviderHeaderPlan`

覆盖范围：

- `behavior`
- source(local / remote / inline)
- request header 元信息

约定：

- `behavior` 的语义边界在 Config 阶段就已固定
- 后续 Rules 模块应消费 `BehaviorPlan`，而不是自行重新匹配 `"domain" / "ipcidr" / "classical"`

## 已稳定的计划层表达

### proxy-provider

当前已固定：

- fetch plan
- lifecycle plan
- parse pipeline
- override plan

### rule-provider

当前已固定：

- fetch plan
- lifecycle plan
- path safety plan
- source / behavior / header plan

### health-check / registration

当前已固定：

- provider health-check 输入
- group effective health-check 输入
- provider health-check registration plan
- `expected-status` 的结构化表达

## 已稳定的 reload 前置输入边界

### DeferredConfigCollections

`DeferredConfigCollections` 当前继续承担：

- 保留原始 deferred 集合
- 为后续模块保留尚未 1:1 深解码的原始配置袋子

其内容包括：

- `Hosts`
- `Tunnels`
- `ProxyProviders`
- `RuleProviders`
- `Proxies`
- `ProxyGroups`
- `Rules`
- `SubRules`
- `Listeners`

### DeferredConfigPlan

`DeferredConfigPlan` 当前用于固定：

- 每类 deferred 集合的名称
- 条目数
- 是否为空
- 后续应归属的 rebuild stage

当前 rebuild stage 约定：

- `ConfigOnly`
- `Rules`
- `Network`
- `Protocols`

这意味着后续做热重载 / 原子切换时，至少已经可以在 snapshot 层知道：

- 这次 reload 涉及哪些 deferred 输入
- 每类输入应交给哪个模块后续重建

### Snapshot 边界

`MihomoConfigSnapshot` 当前已稳定承载：

- `RawText`
- `Format`
- `LoadedAt`
- `RawConfig`
- `ConfigModel`
- `DeferredPlan`

后续原子切换逻辑应优先从 snapshot 获取已冻结的 plan，而不是重新分析原始文本。

## 明确延期到后续模块

### 延期到 `Rules`

- 真实 Rule 对象构建
- 各 RuleType 的执行语义
- `RULE-SET` provider strategy 的运行时绑定
- top-level wrapper 的最终执行语义

### 延期到 `Network` / `Host`

- listener 真实实例化
- 配置热重载文件监听器的真实运行
- provider fetch / update / watch / polling / backoff 的真实执行
- group 向 provider 注册 health-check 任务的真实调度
- reload / runtime composition 的最终原子切换执行

### 延期到 `Protocols`

- provider 解析后代理实体的真实协议实例化
- override 真正应用到具体协议对象

## 进入下一阶段的输入契约

### `Rules` 可以直接依赖

- `MihomoConfigSnapshot`
- `MihomoConfigModel`
- `RuleCatalogConfig`
- `ProxyCatalogConfig`
- `DeferredConfigPlan`

其中：

- `RuleCatalogConfig` 提供已完成结构校验的 `rules / sub-rules / rule-providers`
- `ProxyCatalogConfig` 提供规则目标引用所需的代理目录与组目录
- `DeferredConfigPlan` 提供 rule-provider / rules / sub-rules 在 reload 场景下的 rebuild stage 边界

### `Network` / `Protocols` 后续可直接复用

- `ListenerCatalogConfig`
- provider / group / rule-provider 的输入 plan
- path safety / source / lifecycle / expected-status 等目录信息

## 风险与约束

当前 Config 已形成稳定输入层，但需要遵守以下约束：

- 某些对象目前仍是“计划表达”，不是“真实执行器”
- 后续模块不应绕过这些 plan 回头重新解释原始配置文本
- 若后续阶段发现还缺失输入字段，应优先补到 `Config` 目录模型，再接入执行层
- 若需要扩展 provider / reload / DNS 输入语义，应优先扩展既有 plan，而不是新增一套平行表达

## 下一阶段建议

完成本阶段后，迁移主线应继续向前推进，而不是在 Config 中继续长时间滞留：

- 先进入 `Rules`
- 再进入 `Network`
- 再深化 `Protocols`

Config 后续更适合作为：

- 输入归一化层
- 结构化 plan 提供层
- reload / snapshot 的冻结输入层

而不是继续承接真实运行时执行逻辑。
