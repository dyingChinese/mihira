# Mihira

> 基于 **Mihomo**（Go 代理核心）的 **1:1 逻辑全量迁移**与 **.NET 生态纯 C# 重写**项目。  
> 目标：功能完全对齐、依赖隔离、模块化 DLL、跨平台、跨语言调用、企业级规范化架构、完备中文文档。

## 对齐基线（Mihomo）

- 仓库：https://github.com/MetaCubeX/mihomo
- 分支：`Meta`
- 基线提交：`a84724665eb7f989809abe463c05f5723bd24975`（2026-04-19）

> 后续如需升级基线提交，请同步更新文档中的“对齐基线”与迁移差异清单，并补齐回归测试。

## 解决方案结构（概览）

```
Mihira/
  global.json
  Mihira.sln
  src/
    Mihira.Core/           # 公共核心（仅放“真正公共”的抽象与工具）
    Mihira.Protocols/      # 协议实现（TCP/UDP/HTTP/SOCKS/SS/VLESS...）
    Mihira.Network/        # 网络IO/转发/路由/DNS
    Mihira.Config/         # 配置解析/热加载/持久化/兼容
    Mihira.Rules/          # 规则/策略组/匹配链
    Mihira.Connections/    # 会话/连接池/统计
    Mihira.Host/           # 主入口（编排、生命周期）
  tests/
    Mihira.IntegrationTests/
  samples/
    Mihira.Interop.Runtime/
    Mihira.Interop.NativeAot/
    Mihira.Interop.GrpcGateway/
  docs/
    Mihira-Documentation.md
    Mihira-Documentation.pdf
    diagrams/
```

## 关键约束（必须遵守）

- **依赖完全隔离**：模块不共享业务依赖；任何“公共基础能力”通过 `Mihira.Core` 的自定义抽象封装（避免跨项目透传第三方类型）。
- **版本锁定**：仅使用 .NET 10 LTS / C# 12；禁止预览 API。
- **跨平台**：Windows / Linux / macOS 全平台（x64/arm64）。

## 快速开始（在本地）

1. 安装 .NET 10 SDK（LTS）。
2. 在仓库根目录执行：
   - `dotnet restore`
   - `dotnet build -c Release`

更多说明见：`docs/Mihira-Documentation.md`。

