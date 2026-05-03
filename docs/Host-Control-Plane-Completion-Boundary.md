# Host / Control-Plane Completion Boundary

## 目标

本文件用于固定 `Plan 1: Host 收口` 的阶段边界。

目标不是宣称 Host 已经“生产完成”，而是明确以下内容已经进入稳定边界：

- HTTP runtime 状态字段
- management API 面
- health / readiness 语义
- control-plane route / transport / listener 边界

后续阶段如果继续修改这些内容，应优先视为：

- 在既有 contract 上扩展
- 而不是随意改写既有字段和语义

## 已稳定的核心对象

### 1. HostRuntimeDiagnosticsSnapshot

`HostRuntimeDiagnosticsSnapshot` 已作为 Host 总体诊断聚合对象稳定下来，当前包含：

- `Summary`
- `State`
- `Health`
- `Activation`
- `Config`
- `HttpRuntime`

其中 `HttpRuntime` 已成为 Host 总体诊断的一部分，而不是外围旁路状态。

### 2. HostHttpRuntimeStatusSnapshot

`HostHttpRuntimeStatusSnapshot` 当前已稳定承载以下信息：

- 当前 `Phase`
- `AcceptorName`
- `ListenerName`
- `LastError`
- `IsDraining`
- restart 元数据
- binding mutation 元数据

这意味着 HTTP runtime 的可观测面已经覆盖：

- 当前状态
- 最近一次 restart
- 最近一次 binding mutation
- rollback 是否发生

### 3. HostRuntimeHttpRuntimeDocument

对外暴露层已统一使用 `HostRuntimeHttpRuntimeDocument` 作为共享投影对象。

当前以下输出面应保持字段一致：

- diagnostics renderer document
- `/health`
- `/ready`
- management `HttpRuntimeStatus`

后续若扩展 HTTP runtime 对外字段，应优先扩展此 document，再由各输出面复用。

## 已稳定的 HTTP runtime phase 语义

当前 phase 集合：

- `Created`
- `Starting`
- `Restarting`
- `Running`
- `Stopping`
- `Stopped`
- `Faulted`

约定：

- `Restarting` 表示 runtime 正在经历显式 restart 生命周期
- `Running + IsDraining = true` 表示运行中但不应再被视为 ready
- `Faulted` 表示 runtime 已进入错误态，且应影响 overall health/readiness

## 已稳定的 health / readiness 规则

### Host 与 HTTP runtime 的耦合

Host overall health/readiness 当前已显式受 `HttpRuntime` 影响。

规则如下：

- `HttpRuntime = Running` 且 `IsDraining = false`
  - 不改变 Host 原有 overall health/readiness
- `HttpRuntime = Created / Starting`
  - `Degraded`
  - `Ready = false`
- `HttpRuntime = Restarting`
  - `Degraded`
  - `Ready = false`
- `HttpRuntime = Running` 且 `IsDraining = true`
  - `Degraded`
  - `Ready = false`
- `HttpRuntime = Stopping`
  - `Degraded`
  - `Ready = false`
- `HttpRuntime = Faulted / Stopped`
  - `Unhealthy`
  - `Healthy = false`
  - `Ready = false`

### reason 语义

`reason` 当前已稳定按以下优先级表达：

1. binding mutation failure message
2. restart failure message
3. runtime `LastError`
4. 通用 fallback reason

同时，对进行中的状态使用更细 reason：

- `http-runtime-starting`
- `http-runtime-restarting`
- `http-runtime-binding-updating`
- `http-runtime-draining`

后续如扩展 reason，需保持这些既有语义不回退成更模糊的表述。

## 已稳定的 management API 面

当前 management API 已稳定包含以下 HTTP runtime 相关入口：

- `/api/http-runtime`
- `/api/http-runtime/binding`
- `/api/http-runtime/restart`
- `/api/http-runtime/binding/update`

### method 约束

以下变更型操作必须使用 `POST`：

- `/api/reload`
- `/api/http-runtime/restart`
- `/api/http-runtime/binding/update`

以下只读操作保持 `GET`：

- `/api/runtime`
- `/api/config`
- `/api/modules`
- `/api/http-runtime`
- `/api/http-runtime/binding`

### binding update 结果语义

`HostManagementHttpRuntimeBindingMutationResult` 当前已稳定包含：

- `Accepted`
- `Message`
- `PreviousBindAddress`
- `PreviousPort`
- `CurrentBindAddress`
- `CurrentPort`
- `RuntimePhase`
- `RolledBack`

约定：

- `RolledBack = true`
  - 表示 candidate binding 已进入 mutation 流程，但因 restart 失败等原因被回滚
- `RolledBack = false`
  - 表示未发生 runtime 级回滚
  - 包括成功
  - 也包括参数校验阶段直接拒绝

## 已稳定的 route / transport / listener 边界

### path 规范化

`HostControlPlanePaths` 当前作为共享 path/query 规范化入口。

约定：

- route mapper 处理 path 时应忽略 query string
- trailing slash 应被规范化
- diagnostics 与 management 路由应使用一致的 path 规范化规则

### unified control-plane dispatch

当前 `HostControlPlaneTransportAdapter` 的职责边界稳定为：

- diagnostics 路由转发到 diagnostics transport adapter
- management 路由转发到 management transport adapter
- unknown path 返回 `404`

该层不承担：

- HTTP method 语义判断
- HTTP socket/network IO
- runtime lifecycle 决策

### listener 边界

`HostHttpControlPlaneListener` 当前职责边界稳定为：

- 规范化 HTTP method
- 基于 route 类型判断 method 是否允许
- 把 `Path + Accept` 投影到 control-plane transport request
- 不承担 management 业务逻辑
- 不承担 diagnostics 内容生成

## 已稳定的 runtime mutation 生命周期

### restart

`RestartAsync()` 当前已稳定为以下骨架：

- stop loop
- stop / dispose acceptor
- recreate acceptor
- start runtime
- 更新 restart 元数据

### binding mutation

`UpdateBindingAsync()` 当前已稳定为以下骨架：

- 读取 previous binding
- 构造 candidate binding
- 校验 candidate
- 记录 mutation attempt
- 更新 binding coordinator
- 触发 restart skeleton
- 若 restart 失败则回滚 binding
- 更新 mutation result / rollback 状态

## 本阶段明确未完成的部分

以下内容不属于 `Plan 1` 已完成边界：

- 真实网络监听的生产级实现
- 除 `HttpListener` 外的正式宿主接入方案
- restart / binding mutation 的更复杂并发策略
- reload 与 HTTP runtime 之间更细的协同切换
- provider / config reload 与 runtime binding mutation 的联合事务
- 更完整的权限、认证、授权模型

这些内容可以在后续阶段继续扩展，但应尽量保持本文件定义的对外 contract 不破坏兼容。

## 下一阶段建议

完成本阶段后，建议把重点从 Host/control-plane 收口转回主线迁移：

- `Config`
- `Rules`
- `Network`
- `Protocols`

其中 Host 侧后续更适合作为：

- 支撑运行时接入
- 提供观测与控制面
- 为 reload / provider 生命周期提供外层壳

而不应继续长时间替代主线迁移工作。

