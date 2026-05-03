# Mihira 中文文档（Markdown）

> 本文档为 **Mihira（C#/.NET 10）** 的企业级规范化设计与迁移手册（模板 + 可直接扩写的基线版本）。  
> 对齐基线：Mihomo `Meta` 分支 `a84724665eb7f989809abe463c05f5723bd24975`。

---

## 1. 项目概述

### 1.1 目标与使命

- **1:1 逻辑迁移**：对 Mihomo 核心业务/协议/转发/规则逻辑实现 **完全一致**（行为、边界条件、错误语义）。
- **纯 C# 重写**：使用 C# 12 + .NET 10 LTS（稳定 API），以 TAP/Channel 等原生机制替换 Go 协程/通道。
- **模块化独立 DLL**：每个模块独立编译为 DLL，模块间 **仅通过接口通信**。
- **依赖完全隔离**：模块不共享业务依赖；如需公共能力，通过 `Mihira.Core` **自定义抽象**封装，避免第三方类型在公共 API 透传导致的隐式共享。
- **跨语言调用**：提供三套方案：.NET Runtime 互操作 / NativeAOT / 服务化封装（gRPC/WebAPI）。
- **完备文档**：同时提供 Markdown + PDF 版本（本仓库已生成一版 PDF）。

### 1.2 技术栈

- 语言：C# 12.0
- 运行时：.NET 10 LTS
- 异步：TAP（`Task`/`ValueTask`）、`Channel<T>`
- 性能：`Memory<byte>`/`Span<byte>`、对象池/连接池、可选 `System.IO.Pipelines`

### 1.3 与 Mihomo 的差异（仅技术形态，不改变逻辑）

| 主题 | Mihomo（Go） | Mihira（C#/.NET） |
|---|---|---|
| 并发 | goroutine + channel | Task/ValueTask + Channel\<T\> |
| 网络IO | net + 自定义封装 | Socket/Stream/Pipelines（TAP） |
| 配置 | YAML/JSON（Go 生态） | YAML/JSON（.NET 生态，适配器封装） |
| 依赖管理 | Go module | NuGet（且模块依赖隔离） |

---

## 2. 架构设计

### 2.1 分层架构（Core/Domain/Application/Infrastructure）

![分层架构](./diagrams/png/01-layered-architecture.png)

**原则：**

1. **核心层 Core**：只放抽象（接口/契约/基础工具/异常/诊断），不透传第三方类型。
2. **领域层 Domain**：协议、规则等核心业务模型与逻辑。
3. **基础设施层 Infrastructure**：网络IO、配置持久化、系统调用适配（跨平台）。
4. **应用层 Application**：Host 编排、生命周期、服务调度。

### 2.2 模块依赖图（独立 DLL）

![模块依赖图](./diagrams/png/02-module-deps.png)

**硬性约束（编译时可检查）：**

- 除 `Mihira.Core` 外，不允许出现“横向共享业务依赖”。
- 任何第三方类型不得出现在 `Mihira.Core` 的公共 API 中（否则会迫使所有引用者共享该依赖）。

### 2.3 核心时序图（请求转发）

![请求转发核心时序](./diagrams/png/03-request-sequence.png)

---

## 3. 模块手册（每个 DLL）

> 本章描述每个模块的职责、公开 API 方向、依赖边界与编译方式。

### 3.1 Mihira.Core.dll

**职责**
- 全局异常体系、诊断上下文、基础抽象（日志、配置快照、模块生命周期等）

**API（示例）**
- `Mihira.Core.Logging.IMihiraLogger`
- `Mihira.Core.Modularity.IModule`
- `Mihira.Core.Config.IConfigProvider`

**依赖策略**
- 禁止对外暴露第三方类型（依赖隔离的根基）

### 3.2 Mihira.Protocols.dll

**职责**
- 各类出站/入站协议的握手、封装与编解码（SOCKS/HTTP/SS/VLESS/...）

**设计模式落点**
- 工厂模式：`IProtocolFactory`
- 策略模式：不同协议的 connect/handshake/stream strategy

### 3.3 Mihira.Network.dll

**职责**
- 网络 IO、连接转发、DNS、路由调度

**设计模式落点**
- 策略模式：不同网络栈（Stream/Pipelines）、不同转发策略（TCP/UDP）
- 单例模式：DNS Resolver / Dispatcher（由 Host 保证线程安全单例）

### 3.4 Mihira.Config.dll

**职责**
- 兼容 Mihomo 原生 YAML/JSON 配置
- 配置校验、默认值填充、热重载（观察者模式）

**设计模式落点**
- 适配器模式：Mihomo 配置字段/语义 -> Mihira 内部模型
- 观察者模式：`IConfigProvider.Changed`

### 3.5 Mihira.Rules.dll

**职责**
- 规则链匹配（域名/IP/Geo/策略组/回退等）

**设计模式落点**
- 责任链模式：规则节点串联；首命中规则产出 `RuleDecision`
- 工厂/策略：不同规则类型实例化与执行策略

### 3.6 Mihira.Connections.dll

**职责**
- 连接池、会话、流量统计与核心指标埋点

**设计模式落点**
- 单例模式：连接池（由 Host 保障）

### 3.7 Mihira.Host.dll / Mihira.exe

**职责**
- 服务启动、生命周期管理、模块编排（Application 层）
- 把基础设施适配注入到各模块抽象中（例如日志、系统调用、文件系统）

---

## 4. 迁移手册（Go → C# 重写要点）

### 4.1 并发模型映射（goroutine/channel → Task/Channel）

| Go | C#/.NET |
|---|---|
| `go func()` | `Task.Run` / async 方法 |
| `chan T` | `Channel<T>` |
| `select` | `await Task.WhenAny` / `ChannelReader.WaitToReadAsync` |
| context cancel | `CancellationToken` |

**强制规则：**
- 网络 IO 必须全链路异步（TAP），不得阻塞线程池（尤其是高并发转发路径）。
- 控制面（配置热更新/统计聚合）可使用后台服务 Task + Channel 解耦。

### 4.2 错误语义对齐（重要）

- Mihomo 中“返回 error”对应 C# 的异常或 `Result` 模式；但为确保行为一致：
  1. **可恢复**错误（例如规则未命中、解析失败但可回退）→ 返回显式状态/结果
  2. **不可恢复**错误（协议握手失败、不可用依赖）→ 抛出 `MihiraException` 派生异常
- 任意未捕获异常均视为缺陷：必须落日志并转换为可诊断错误。

### 4.3 依赖替换方案（必须遵守依赖隔离）

**关键点：不要把第三方类型暴露到 Core 公共 API**。

推荐做法：

1. Core 定义抽象（日志、文件系统、时间、DNS、指标）
2. Host/Infrastructure 引入第三方实现（如 Logging、Yaml 解析、Metrics）
3. 通过适配器把第三方能力“收敛”到 Core 抽象，再注入模块

---

## 5. 编译与部署

### 5.1 环境搭建

- 安装 .NET 10 SDK（LTS）
- 仓库根目录的 `global.json` 已锁定 SDK：`10.0.100`

### 5.2 编译命令

```bash
dotnet restore Mihira.sln
dotnet build Mihira.sln -c Release
dotnet test Mihira.sln -c Release
```

### 5.3 跨平台发布（示例）

> 说明：目标平台为 Windows/Linux/macOS 的 x64/arm64；具体 RID 以 .NET 10 官方 RID 为准。

```bash
# 例：发布 Host（自包含/框架依赖均可按需选择）
dotnet publish src/Mihira.Host/Mihira.Host.csproj -c Release -r linux-x64 --self-contained false
```

### 5.4 Docker

根目录提供 `Dockerfile`（两阶段构建）。

---

## 6. 跨语言调用（3 套标准方案 + 示例）

> 样例工程位于：`samples/`

### 6.1 方案 A：.NET Runtime 互操作（直接调用标准 DLL）

样例：`samples/Mihira.Interop.Runtime`

**Python（pythonnet）示例**

```python
import clr
clr.AddReference(r"path/to/Mihira.Interop.Runtime.dll")
from Mihira.Interop.Runtime import MihiraApi

print(MihiraApi.GetVersion())
print(MihiraApi.Add(1, 2))
```

**Java（思路）**

- 使用 `dotnet-host`（hostfxr）或第三方桥接，在 JVM 内加载 CLR 并反射调用静态方法；
- 推荐服务化（6.3）以降低集成复杂度。

### 6.2 方案 B：Native AOT（生成无依赖原生库）

样例：`samples/Mihira.Interop.NativeAot`

**导出函数（C ABI）**

- `mihira_add(int a, int b) -> int`
- `mihira_version() -> const char* (UTF-8)`

**Python（ctypes）示例**

```python
import ctypes

lib = ctypes.CDLL("./libMihira.Interop.NativeAot.so")  # Linux 示例
lib.mihira_add.argtypes = [ctypes.c_int, ctypes.c_int]
lib.mihira_add.restype = ctypes.c_int

print(lib.mihira_add(1, 2))
```

**C/C++（头文件示例）**

```c
int mihira_add(int a, int b);
const char* mihira_version(void);
```

### 6.3 方案 C：服务化封装（gRPC/WebAPI）

样例：`samples/Mihira.Interop.GrpcGateway`

**运行**

```bash
dotnet run --project samples/Mihira.Interop.GrpcGateway
```

- HTTP：`GET /healthz`、`GET /api/version`
- gRPC：`Mihira.GetVersion`、`Mihira.Add`

**Python（grpcio）示例（伪代码）**

```python
# 生成代码：python -m grpc_tools.protoc -I. --python_out=. --grpc_python_out=. mihira.proto
import grpc
import mihira_pb2, mihira_pb2_grpc

ch = grpc.insecure_channel("127.0.0.1:5000")
stub = mihira_pb2_grpc.MihiraStub(ch)
print(stub.GetVersion(mihira_pb2.GetVersionRequest()).version)
```

---

## 7. 开发规范（必须遵守）

### 7.1 C# 编码规范

- 严格遵循微软官方命名与格式规范
- 公共 API 必须具备 XML 注释（用于生成 API 文档）

### 7.2 设计模式使用规则（禁止过度设计）

- 单例：全局配置、DNS、连接池（线程安全 + 生命周期可控）
- 工厂：协议实例、规则处理器创建
- 策略：不同协议/路由/转发策略
- 适配器：兼容 Mihomo 配置与网络 IO
- 观察者：配置热更新、连接状态监听
- 责任链：规则匹配、请求过滤链路

---

## 8. 故障排查

### 8.1 异常与日志

- 所有异常必须带：错误码、上下文、堆栈
- 发生异常时必须能定位：请求ID/连接ID/入站/出站/规则命中/协议类型

### 8.2 常见问题（模板）

- 配置热重载后规则未生效：检查快照版本是否更新、订阅链路是否丢失
- 连接池泄漏：检查 `IAsyncDisposable` 路径与异常分支是否归还
- DNS 异常：检查解析策略（直连/代理）与缓存 TTL

---

## 9. 验收标准（Checklist）

- [ ] 功能：与 Mihomo 基线提交逻辑完全一致（协议/转发/规则）
- [ ] 模块化：所有 DLL 独立编译，模块间接口通信，无强耦合
- [ ] 依赖隔离：无跨模块共享业务依赖；Core 不透传第三方类型
- [ ] 兼容性：Windows/Linux/macOS + x64/arm64 可运行
- [ ] 跨语言：三套方案均可调用（Runtime/NativeAOT/gRPC）
- [ ] 文档：Markdown + PDF 完整可用
- [ ] 测试：核心逻辑无盲区（覆盖协议/规则/转发）

