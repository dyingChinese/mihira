# Protocols Completion Boundary

## 目标

本文件用于固定 `Plan 5: Protocols` 的阶段边界。

这里的“完成”不是指 `Mihira.Protocols` 已经实现完整 Mihomo 协议栈，而是指：

- `ProxyCatalog + NetworkRuntimeCatalog` 已可稳定映射为 protocol runtime catalog
- outbound selection / group selection / dialer chain / factory / forwarder 已形成固定 contract
- `DIRECT / SOCKS5 / HTTP CONNECT` 的最小真实执行闭环已成立
- `Network` 后续可以把真实 dispatch 委托给 `Protocols`，而不必重新解释代理配置

## 当前结论

`Mihira.Protocols` 现在已经形成 **协议运行时目录层 + 最小协议执行层**，核心产物包括：

- `ProtocolRuntimeCatalog`
- `ProtocolOutboundSelector`
- `DefaultProtocolGroupSelector`
- `DefaultProtocolFactory`
- `BidirectionalStreamForwarder`
- `DirectProxyProtocol`
- `Socks5ProxyProtocol`
- `HttpConnectProxyProtocol`

## 已稳定的运行时目录

### 1. 协议目录

当前已稳定：

- `ProtocolRuntimeCatalog`
- `OutboundProtocolNode`
- `BuiltinProtocolNode`
- `RemoteEndpointProtocolNode`
- `ProtocolGroupNode`

### 2. 选择与创建 contract

当前已稳定：

- `ProtocolSelectionPlan`
- `ProtocolSelectionResult`
- `ProtocolFactoryRegistry`
- `ProtocolOutboundSelector`
- `DefaultProtocolGroupSelector`

其覆盖的语义包括：

- concrete outbound 解析
- group outbound 解析
- dialer-proxy chain 解析
- built-in / remote endpoint / group 三类 outbound 表达

### 3. 连接与转发 contract

当前已稳定：

- `ProtocolConnectContext`
- `ProtocolConnectContextBridge`
- `ProtocolConnectResult`
- `IProtocolForwarder`
- `ProtocolForwardContext`
- `BidirectionalStreamForwarder`

这意味着 `Protocols` 当前已经不仅有“目录”，还具备最小 connect + forward 执行骨架。

## 已稳定的协议计划表达

### 1. instantiation / execution

当前已固定：

- `ProtocolInstantiationPlan`
- `ProtocolExecutionPlan`
- `RemoteEndpointProtocolPlan`

覆盖的语义包括：

- 是否可直接实例化
- 是否需要 factory
- 是否需要 dialer-proxy chain
- connect result / forwarding pipeline / bidirectional relay 能力标记
- remote host/port / UDP associate / auth / TLS-like handshake 计划表达

### 2. 协议语义分类

当前已稳定：

- `ProtocolFamily`
- `ProtocolTransportKind`
- `ProtocolAuthenticationKind`
- `ProtocolSecurityKind`

这些类型当前用于：

- outbound 目录的能力分类
- factory / execution 层的最小类型约束
- 避免后续模块重复从原始配置推断协议属性

## 已稳定的 runtime state contract

### 1. group selection runtime state

当前 `ProtocolGroupRuntimeState` 与 `InMemoryProtocolGroupStateStore` 已稳定提供：

- `PreferredOutboundName`
- `LastSelectedOutboundName`
- `LastSelectedAt`
- `LastStrategy`
- `SelectionCount`
- `LastCandidateCount`
- `LastHealthyCandidateCount`
- member 级 `IsHealthy / LastLatencyMs / LastCheckedAt`

约定：

- group runtime state 不再只是“健康占位”
- 后续 diagnostics / reload / runtime composition 可直接读取 group 最近一次的选择语义

### 2. factory runtime state

当前 `DefaultProtocolFactory` 已稳定公开：

- `ProtocolFactoryRuntimeState`

其状态字段包括：

- `CreateCount`
- `FailureCount`
- `LastCreatedAt`
- `LastFailedAt`
- `LastProtocolType`
- `LastProtocolName`
- `LastErrorType`

### 3. forwarder runtime state

当前 `BidirectionalStreamForwarder` 已稳定公开：

- `ProtocolForwarderRuntimeState`

其状态字段包括：

- `ForwardCount`
- `CompletedCount`
- `FailedCount`
- `CancelledCount`
- `StartedAt`
- `CompletedAt`
- `FailedAt`
- `CancelledAt`
- `LastTraceId`
- `LastTargetHost`
- `LastTargetPort`
- `LastErrorType`

## 已稳定的最小真实执行闭环

### 1. 最小协议实现

当前已具备最小真实执行实现：

- `DirectProxyProtocol`
- `Socks5ProxyProtocol`
- `HttpConnectProxyProtocol`

### 2. 闭环路径

当前已形成的最小真实闭环包括：

- `Rules -> Network -> Protocols`
- `DispatchRequest.SelectedOutboundName`
- `DefaultNetworkDispatcher`
- `DefaultProtocolFactory`
- `BidirectionalStreamForwarder`

同时已覆盖：

- `dialer-proxy chain` 递归 connector
- protocol connect / forward / failure cleanup
- trace / attributes 贯通

## 已稳定的 builder 桥接 contract

### `MihomoProtocolRuntimeCatalogBuilder`

当前已稳定：

- `ProxyCatalog` -> outbound protocol 目录
- group 目录桥接
- `ProtocolDescriptor` 桥接
- built-in / group / dialer-proxy chain 计划表达

这意味着 `Protocols` 当前不需要重新解释：

- 原始 proxy 配置文本
- 原始 group 文本
- Network 已经固定好的 dispatch/runtime 计划

## 明确延期到后续执行层

### 延期到更完整协议实现

- `Shadowsocks / VMess / VLESS / Trojan / TUIC` 等更多协议处理器
- 更完整的认证与握手细节
- 真实 TLS / cipher / packet relay
- UDP relay / UDP associate / QUIC session 的深化实现

### 延期到更后续的联动层

- protocol runtime state 与 host diagnostics 的更细聚合
- factory / forwarder / group state 的真实热切换协调
- 与 `Network` 的真实 socket / packet lifecycle 更细粒度联动

## 当前输入契约

`Protocols` 当前依赖：

- `MihomoConfigModel`
- `NetworkRuntimeCatalog`
- `ProtocolDescriptor`
- `DispatchRequest`

同时向后续模块稳定暴露：

- `ProtocolRuntimeCatalog`
- group / factory / forwarder runtime state
- 最小 connect / forward 执行骨架

### 后续模块应遵守的约束

- 不应回退到重新解释原始 proxy 配置
- 若需要补充协议字段，应优先补回 `Protocols` 目录模型
- 应优先消费 `Protocols` 暴露的 catalog / state / connect-forward contract，而不是平行构建一套协议输入层

## 风险与约束

当前 `Protocols` 已完成阶段收口，但仍需明确：

- 现在是“最小协议执行层”，不是完整协议栈
- 当前重点在 runtime contract 稳定，而不是所有协议类型都已成熟
- 后续若继续补协议类型，应优先复用现有 selection / factory / forwarder / state contract

## 下一阶段建议

完成本阶段后，迁移主线可以从模块补齐转向：

- host/runtime composition 的持续深化
- 更系统的模块回归测试
- 对已后置的 `Rules` / `Protocols` 边缘语义再做增量收口
