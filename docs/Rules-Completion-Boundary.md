# Rules Completion Boundary

## 目标

本文件用于固定 `Plan 3: Rules 补齐` 的阶段边界。

这里的“完成”不是指 `Mihira.Rules` 已经对齐 Mihomo 的全部运行时细节，而是指：

- `Mihira.Config` 产出的 `RuleCatalogConfig` 已经可以稳定转换为 `Rules` 运行时目录
- 主要规则节点、`RULE-SET`、logic rules、wrapper contract 已经形成可复用 runtime contract
- `Rules` 已经能够向 `Network` 提供稳定规则输入，而不是要求 `Network` 重新解释原始规则字符串

## 当前结论

`Mihira.Rules` 现在已经形成可供 `Network` 直接消费的 **规则运行时目录层**，核心产物包括：

- `RuleKind`
- `RuleNode`
- `RuleRuntimeCatalog`
- `RuleProviderRuntimeCatalog`
- `RuleWrapperCatalog`
- `DefaultRuleEngine`

当前阶段的重点已经不是“把规则字符串重新保存一份”，而是：

- 固定规则树结构
- 固定 provider strategy / binding 语义
- 固定 wrapper 统计与执行来源 contract
- 固定 builder 与 engine 的基本一致性边界

## 已稳定的运行时目录

### 1. 规则目录对象

当前已稳定：

- `RuleKind`
- `RuleRuntimeCatalog`
- `RuleProviderRuntimeCatalog`
- `RuleWrapperCatalog`

### 2. 规则节点类型

当前已稳定的节点类型：

- `AtomicRuleNode`
- `AddressRuleNode`
- `ProcessRuleNode`
- `RangeRuleNode`
- `InboundRuleNode`
- `NetworkRuleNode`
- `LogicRuleNode`
- `RuleSetReferenceNode`

### 3. 规则执行骨架

当前已稳定的最小执行骨架：

- `DefaultRuleEngine`
- top-level rule 链式匹配
- `AND / OR / NOT`
- `SUB-RULE`
- `RULE-SET`
- 常见 atomic/address/process/range/inbound/network 规则的最小命中路径

这意味着当前 `Rules` 不再只是“目录/计划”，而已经包含最小真实执行闭环。

## 已稳定的 provider runtime contract

### 1. strategy / binding

当前 `RuleProviderRuntimeNode` 已稳定包含：

- `RuleProviderStrategyPlan`
- `RuleProviderBindingPlan`
- `InlinePayload`
- 预编译 provider payload

支持的 strategy：

- `domain`
- `ipcidr`
- `classical`

### 2. 预编译 provider payload

当前 provider 预编译结果已固定为：

- `DomainEntries`
- `IpCidrEntries`
- `ClassicalRuleNodes`

约定：

- `RULE-SET` 执行路径优先消费这些预编译结果
- engine 不应再回退到运行时临时重解析 provider payload 字符串

### 3. classical provider 约束

当前 classical provider 已固定：

- 顶层不允许 `MATCH / RULE-SET / SUB-RULE`
- 递归逻辑 payload 中同样不允许把这些类型嵌套进去绕过

这意味着 provider strategy 的约束边界已经下沉到 runtime catalog 构建阶段。

## 已稳定的规则结构语义

### 1. `RULE-SET`

当前已稳定：

- 参数映射：`src / no-resolve`
- `RuleSetReferenceNode.Provider`
- `RULE-SET,src` 在 `ipcidr` provider 上的 source-scope 执行一致性

### 2. logic rules

当前已稳定：

- `AND / OR / NOT / SUB-RULE` 子表达式抽取
- 递归逻辑节点构建
- child-count 约束

当前 child-count 规则：

- `NOT = 1`
- `AND >= 2`
- `OR >= 2`
- `SUB-RULE = 1`

### 3. wrapper contract

当前 `RuleWrapperState` 已固定：

- `Disabled`
- `HitCount / MissCount / EvaluationCount`
- `HitAt / MissAt / EvaluatedAt`
- `Scope`
- `ScopeName`
- `Order`
- `LastTraceId`
- `LastSelectedOutboundName`
- `LastPolicyName`

约定：

- top-level / sub-rule wrapper 在构建阶段就写入来源和顺序
- `SUB-RULE` 顶层 wrapper 命中后，应保留最终由子规则选出的策略结果

## 已稳定的 RuleType 一致性边界

### 1. builder 与 engine 已对齐的点

当前已明确收口：

- `RULE-SET,src` + `ipcidr` provider 的 source-scope 一致性
- classical provider 逻辑 payload 预编译后直接参与 engine 执行
- `IP-SUFFIX / SRC-IP-SUFFIX` 的 builder / engine 语义对齐
- `IP-CIDR6` 的 catalog -> engine IPv6 匹配链路

### 2. 已前置拦截的明显坏输入

当前 builder 已前置拒绝：

- 无效 regex
- 空 regex payload
- 无效 port / DSCP / UID
- 无效 IP prefix
- 空 `IN-NAME / IN-TYPE / IN-USER` 片段
- 无效 `IP-ASN / SRC-IP-ASN`
- 空 `GEOIP / SRC-GEOIP / GEOSITE`
- 空 `DOMAIN*`
- 空 `PROCESS-*`
- 语义不成立的 logic child-count

这意味着运行时目录里“明显坏规则输入”的比例已经显著下降。

## 已稳定的语义注解

当前 `AtomicRuleSemantics` 及相关节点语义已固定：

- source scope
- no-resolve
- requires-resolve-ip
- geodata / mmdb / process-lookup 依赖声明
- regex / wildcard / range payload 标记
- payload 标准化

这些语义注解当前主要用于：

- Rules 层自身的结构表达
- 后续 `Network` / `Protocols` 判断依赖能力
- 避免后续模块重新解释原始规则文本

## 明确延期到后续模块

### 延期到 `Network`

- 真实 metadata 注入
- `ResolveIP` / `FindProcess` helper 的真实执行
- 与真实入站/连接/数据包流的持续联动
- wrapper 在真实请求路径中的长期统计管理

### 延期到更后续的联动层

- geodata / mmdb 的真实初始化与查询
- provider strategy 的真实增量更新与热切换
- 规则结果与真实 outbound / connection dispatch 的完整联动
- 其余 RuleType 的更细语义对齐与边缘行为补齐

## 进入 Network 的输入契约

`Network` 模块现在可以直接依赖：

- `RuleRuntimeCatalog`
- `RuleProviderRuntimeCatalog`
- `RuleWrapperCatalog`
- `DefaultRuleEngine`

其中：

- `RuleRuntimeCatalog` 提供规则树、逻辑节点与 `RULE-SET` 绑定
- `RuleProviderRuntimeCatalog` 提供 strategy / binding / 预编译 provider payload
- `RuleWrapperCatalog` 提供 top-level / sub-rule wrapper 状态容器
- `DefaultRuleEngine` 提供最小真实规则执行路径

### Network 侧应遵守的约束

- 不应重新解释原始规则字符串
- 若需要规则字段或语义，应优先补回 `Rules` 目录模型
- 应优先消费 `Rules` 暴露的节点、strategy、wrapper、semantics，而不是平行构建一套解释

## 风险与约束

当前 `Rules` 已足够进入 `Network`，但仍需明确：

- 当前是“最小真实执行器 + 稳定运行时目录”，不是 Mihomo 全量规则执行器
- 某些 helper/metadata 依赖仍由后续模块提供
- 规则语义虽然已明显收口，但仍有后续批次可继续补的边界行为

## 下一阶段建议

完成本阶段后，迁移主线应切换到：

- `Network`

`Rules` 后续更适合作为：

- 规则目录提供层
- provider strategy/runtime binding 提供层
- wrapper 状态与最小规则执行器提供层

而不是继续长时间承担更下游的连接/调度职责。
