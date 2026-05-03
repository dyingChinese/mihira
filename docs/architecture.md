# 架构说明（简版）

## 分层与依赖方向

依赖方向：`Mihira.App` → `Mihira.Core` → `Mihira.Infrastructure`

- Mihira.App  
  - Avalonia UI（MVVM）：窗口、页面、命令与绑定、托盘入口
  - 只负责交互与展示，不直接做文件/网络/进程细节

- Mihira.Core  
  - 业务与领域：设置、配置（YAML）、订阅、内核生命周期、后台定时
  - 所有 IO/网络/进程/解析入口统一 try/catch 并返回中文可读信息

- Mihira.Infrastructure  
  - 具体 IO：文件系统、HTTP 下载、进程启动/等待/终止、系统集成（Windows 系统代理/开机自启）
  - 非 Windows 平台会返回“暂不支持”的友好结果，保证不崩溃

## 关键数据目录

使用 `Environment.SpecialFolder.ApplicationData`，在其下创建：

- settings.json：应用设置
- subscriptions.json：订阅列表
- config.yaml：默认配置
- providers/：订阅下载内容
- backups/：配置备份
- kernels/：内核默认存放路径

