# Mihira 迁移总收束

## 当前结论

截至当前阶段，`Mihira` 已完成针对 Mihomo 的 **目录级迁移骨架**：

- `Config`
- `Rules`
- `Network`
- `Protocols`

这意味着：

- 四个核心模块的输入/输出边界已经固定
- 模块之间的依赖方向已经明确
- 配置文本不再需要在后续模块被重复解释
- 已具备进入“真实执行层实现”的前提

这也意味着：

- 目前完成的是 **目录、计划、桥接、生命周期骨架**
- 还不是完整可运行的 Mihomo 等价实现

## 模块状态

### 1. Config

状态：完成目录级迁移

已完成：

- 原始配置入口
- 默认值注入
- YAML / JSON 规范化
- 配置段运行时目录
- provider / listener / rule / proxy 结构语义
- provider 生命周期计划、路径安全计划、parse pipeline

未完成：

- provider 真正 fetch/update/watch 执行
- 真实监听器实例化输入下沉
- 代理协议对象真实构建

边界文档：

- `docs/Config-Completion-Boundary.md`

### 2. Rules

状态：完成目录级迁移

已完成：

- 规则树目录
- 原子/逻辑/RuleSet 节点
- provider strategy / binding 计划
- wrapper 状态与批量包装目录
- 规则结构校验与语义注解

未完成：

- 真实匹配执行
- metadata/helper 执行
- geodata/mmdb 实时联动

边界文档：

- `docs/Rules-Completion-Boundary.md`

### 3. Network

状态：完成目录级迁移

已完成：

- listener/tunnel/dispatch 目录
- recreate / hot reload / queue / callback / ingress 计划
- inbound listen / tunnel listener 计划
- NAT / DNS dialer / process lookup / sniffer dispatcher 依赖目录

未完成：

- 真实监听器
- 真实 TCP/UDP 转发
- NAT/session/runtime loop

边界文档：

- `docs/Network-Completion-Boundary.md`

### 4. Protocols

状态：完成目录级迁移

已完成：

- outbound/group 协议目录
- built-in / remote endpoint 类型化节点
- outbound selector / factory registry
- connect context / connect result / forwarder 骨架
- protocol family / transport / auth / security 计划

未完成：

- 真实协议工厂
- 真实握手与认证
- 真实 relay / UDP associate / QUIC session

边界文档：

- `docs/Protocols-Completion-Boundary.md`

## 当前依赖链

已经固定的模块输入方向：

1. `Config`
2. `Rules` 依赖 `Config`
3. `Network` 依赖 `Config + Rules`
4. `Protocols` 依赖 `Config + Network`

关键输入契约：

- `MihomoConfigModel`
- `RuleRuntimeCatalog`
- `RuleWrapperCatalog`
- `NetworkRuntimeCatalog`
- `ProtocolDescriptor`

## 当前最重要的成果

### 1. 解释权已经收口

原始配置文本的解释被逐步收敛到对应模块，不再需要在下游模块重复解析。

### 2. 模块边界已经稳定

每个模块现在都有：

- 运行时目录
- 完成边界
- 延期项
- 输入契约

### 3. 后续实现顺序已经可以工程化

后续不需要再先做“大范围设计”，可以直接进入某个模块的真实执行层。

## 尚未完成的本质问题

当前缺少的不是“结构”，而是“执行”。

最核心的未实现内容：

1. `Protocols` 真实协议处理器
2. `Network` 真实 dispatcher / relay / listener
3. `Rules` 真实匹配执行器
4. `Config` 中 provider 真正运行器

## 推荐的真实执行层起点

如果要开始把系统做成真正可运行，建议顺序如下：

### 路径 A：先从 Protocols 开始

推荐度：最高

原因：

- `Protocols` 已经有最清晰的骨架
- `IProtocolFactory / IProxyProtocol / ProtocolConnectResult / IProtocolForwarder` 已齐
- 可以先实现最小闭环协议：
  - `DIRECT`
  - `SOCKS5`
  - `HTTP`

完成后收益：

- `Network` 很快就能接入真实 outbound
- 可以尽早打通端到端最小链路

### 路径 B：先从 Network 开始

推荐度：中

原因：

- Network 骨架完整，但如果没有真实协议处理器，很多执行路径仍然只能停在抽象层

更适合：

- 你希望先把 listener/dispatcher/tunnel 的 runtime loop 搭起来

### 路径 C：先从 Rules 开始

推荐度：中低

原因：

- 规则执行器可以先做，但没有 Network/Protocols 的真实流量，验证闭环偏弱

## 推荐的下一步任务包

建议直接开启一个“最小可运行闭环”任务包：

1. `Protocols`
   - 实现 `DIRECT` 协议处理器
   - 实现 `SOCKS5` 协议处理器
   - 实现 `HTTP` 协议处理器
2. `Network`
   - 实现最小 dispatcher
   - 用 `DispatchRequest + ProtocolOutboundSelector + IProtocolFactory` 打通
3. `Rules`
   - 先做最小规则执行器
   - 至少支持 `MATCH` 和几类常见原子规则

## 建议的回归策略

在进入真实执行层前或同时，建议增加三类测试：

1. 目录构建回归测试
2. 边界契约测试
3. 最小端到端执行测试

## 当前参考文档

- `docs/Migration-Progress.md`
- `docs/Config-Completion-Boundary.md`
- `docs/Rules-Completion-Boundary.md`
- `docs/Network-Completion-Boundary.md`
- `docs/Protocols-Completion-Boundary.md`

