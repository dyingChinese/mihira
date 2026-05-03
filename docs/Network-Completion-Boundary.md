# Network Completion Boundary

## 目标

本文件用于固定 `Plan 4: Network` 的阶段边界。

这里的“完成”不是指 `Mihira.Network` 已经实现完整的监听器、连接转发、NAT、DNS dialer、sniffer 执行层，而是指：

- `Config + Rules + Wrapper` 已可稳定桥接为 `Network` 运行时目录
- listener / tunnel / dispatch 的计划表达与最小 runtime state 已形成固定 contract
- `RuleDrivenNetworkDispatcher -> DefaultNetworkDispatcher` 的最小调度闭环已成立
- `Protocols` 后续可以基于 `Network` 的稳定输入继续深化，而不必回头重新解释 `Config` / `Rules`

## 当前结论

`Mihira.Network` 现在已经形成 **网络运行时目录层 + 最小调度桥接层**，核心产物包括：

- `NetworkRuntimeCatalog`
- `ListenerRuntimeCatalog`
- `TunnelRuntimeCatalog`
- `DispatchRuntimeCatalog`
- `NetworkLifecycleCatalog`
- `NetworkDependencyCatalog`
- `DefaultNetworkDispatcher`
- `RuleDrivenNetworkDispatcher`
- `NetworkDispatchState`

## 已稳定的运行时目录

### 1. 目录模型

当前已稳定：

- `NetworkRuntimeCatalog`
- `ListenerRuntimeCatalog`
- `TunnelRuntimeCatalog`
- `DispatchRuntimeCatalog`
- `NetworkLifecycleCatalog`
- `NetworkDependencyCatalog`

### 2. listener plan

当前 listener 侧已固定：

- `ListenerRecreatePlan`
- `InboundListenPlan`
- `TunnelListenerPlan`

覆盖的语义包括：

- listener recreate order
- allow-lan / bind-address 输入
- pre-resolve listen 校验
- TFO / MPTCP 能力标记
- tunnel listener 的 target 校验、special proxy 注入、inbound context 包装

### 3. tunnel plan

当前 tunnel 侧已固定：

- `TunnelStatusRuntime`
- `TunnelModeRuntime`
- `TunnelUpdatePlan`
- `TunnelQueuePlan`
- `TunnelCallbackPlan`
- `TunnelIngressPlan`

覆盖的语义包括：

- rule/proxy/listener hot-swap 计划
- queue / worker / lazy init 计划
- callback / config mutex 计划
- tcp/udp ingress 与 inbound context 包装

### 4. dispatch 与依赖目录

当前已固定：

- `DispatchExecutionPlan`
- `NatPlan`
- `DnsDialerPlan`
- `ProcessLookupPlan`
- `SnifferDispatcherPlan`

这意味着 `Network` 已经能向后续模块表达：

- dispatch 依赖哪些系统能力
- 这些能力当前是否启用
- 当前阶段是否预期存在真实执行器

## 已稳定的 runtime state contract

### 1. listener runtime state

当前 `ListenerRuntimeCatalog` 已稳定包含：

- `Definitions`
- `State`
- `RecreatePlan`
- `InboundListen`
- `TunnelListener`

其中 `ListenerRuntimeState` 当前固定为：

- `ActiveListenerCount`
- `CurrentBindAddress`
- `CurrentAllowLan`
- `ReloadGeneration`
- `RecreateGeneration`
- `LastReloadAt`
- `LastRecreateAt`

约定：

- listener 不再只有静态 recreate/listen plan
- `NetworkRuntimeCatalog` 应同时提供最小可观察 runtime snapshot

### 2. tunnel runtime state

当前 `TunnelRuntimeCatalog` 已稳定包含：

- `Status`
- `Mode`
- `State`
- `UpdatePlan`
- `QueuePlan`
- `CallbackPlan`
- `IngressPlan`

其中 `TunnelRuntimeState` 当前固定为：

- `CurrentStatus`
- `CurrentMode`
- `ReloadGeneration`
- `RuleHotSwapCount`
- `ProxyHotSwapCount`
- `ListenerHotSwapCount`
- `LastReloadAt`
- `LastRuleHotSwapAt`
- `LastProxyHotSwapAt`
- `LastListenerHotSwapAt`

约定：

- tunnel 不再只有静态 update plan
- runtime catalog 应可表达当前 mode/status 与 reload/hot-swap 边界

### 3. dispatch runtime state

当前 `DefaultNetworkDispatcher` 与 `RuleDrivenNetworkDispatcher` 已固定公开：

- `NetworkDispatchState`

其状态字段包括：

- dispatch / completed / failed / cancelled 计数
- `LastTraceId`
- `LastSourceTag`
- `LastDestinationHost`
- `LastDestinationPort`
- `LastSelectedOutboundName`
- `LastProtocolType`
- `LastGroupName`
- `LastErrorType`

约定：

- dispatcher 不再只是“执行一次 dispatch 的黑盒”
- 后续 diagnostics / reload / runtime composition 可直接读取最小 dispatch state

## 已稳定的调度桥接 contract

### 1. `RuleDrivenNetworkDispatcher`

当前已稳定：

- rule -> outbound 决策桥接
- trace / attributes 合并透传
- `RuleDecision` 到 `DispatchRequest` 的稳定映射

其职责边界是：

- 负责调用 `IRuleEngine`
- 负责把规则结果投影到 `DispatchRequest`
- 不负责协议连接和流量转发

### 2. `DefaultNetworkDispatcher`

当前已稳定：

- outbound 解析
- group 选择
- dialer-proxy chain 解析与 connector 递归
- protocol connect / forward
- failure cleanup
- trace / attributes 贯通

其职责边界是：

- 负责 network -> protocol 调度桥
- 不负责 rule 评估
- 不承担 listener / tunnel 真实生命周期管理

## 已稳定的 builder 桥接 contract

### `MihomoNetworkRuntimeCatalogBuilder`

当前已稳定：

- 接收 `MihomoConfigModel + RuleRuntimeCatalog + RuleWrapperCatalog`
- 桥接 listener / tunnel / dispatch 三类输入
- 生成 dependency catalog
- 生成 listener/tunnel 的初始 runtime state

这意味着 `Network` 当前不需要重新解释：

- 原始 listener 配置文本
- 原始 rules/provider 字符串
- wrapper 的运行时来源信息

## 明确延期到后续模块

### 延期到 `Protocols`

- 真实 outbound protocol 实例
- 连接建立与数据转发的完整实现
- UDP sender / session / packet relay
- 协议级握手与流量编解码
- network dispatch 与 protocol execution 的更细运行时联动

### 延期到更后续的执行层

- listener 的真实启动/停止/recreate orchestrator
- tunnel 的真实 rule/proxy/listener hot-swap orchestrator
- NAT table 的真实会话维护
- DNS dialer 的真实 resolver/service 执行
- process lookup 的真实平台实现
- sniffer dispatcher 的真实内容嗅探与目标改写

## 进入 Protocols 的输入契约

`Protocols` 模块现在可以直接依赖：

- `NetworkRuntimeCatalog`
- `DispatchRequest`
- `DefaultNetworkDispatcher`
- `RuleDrivenNetworkDispatcher`

其中：

- `NetworkRuntimeCatalog` 提供 listener / tunnel / dispatch / lifecycle / dependencies 的目录与初始 runtime state
- `DispatchRequest` 提供来自 `Rules` 的协议选择入口
- dispatcher 提供最小真实调度桥与状态容器

### Protocols 侧应遵守的约束

- 不应回头重新解释 `Config` 或 `Rules`
- 若协议执行层需要新增网络字段，应优先补回 `Network` 目录模型
- 应优先消费 `Network` 暴露的 catalog / plan / state，而不是平行维护一套网络输入解释

## 风险与约束

当前 `Network` 已足够进入 `Protocols`，但仍需明确：

- 当前是“运行时目录层 + 最小调度桥接层”，不是完整网络栈
- listener/tunnel state 目前仍是最小快照，不是完整 orchestrator
- 真正的 socket / packet / NAT / sniffer 行为仍待后续模块接入

## 下一阶段建议

完成本阶段后，迁移主线应切换到：

- `Protocols`

`Network` 后续更适合作为：

- network catalog / lifecycle / dependency 提供层
- listener/tunnel/dispatch state 提供层
- rules -> protocols 的中间调度桥

而不是继续长时间承担更下游的协议执行细节。
