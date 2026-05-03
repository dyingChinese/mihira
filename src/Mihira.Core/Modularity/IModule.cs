namespace Mihira.Core.Modularity;

/// <summary>
/// 模块生命周期抽象（Host 负责编排）。
/// </summary>
public interface IModule : IAsyncDisposable
{
    /// <summary>
    /// 模块名（用于日志、诊断、版本管理）。
    /// </summary>
    string Name { get; }

    /// <summary>
    /// 模块版本（SemVer）。
    /// </summary>
    string Version { get; }

    /// <summary>
    /// 初始化（不得阻塞线程；遵循 TAP）。
    /// </summary>
    ValueTask InitializeAsync(CancellationToken cancellationToken);

    /// <summary>
    /// 启动（进入工作状态）。
    /// </summary>
    ValueTask StartAsync(CancellationToken cancellationToken);

    /// <summary>
    /// 停止（释放资源、停止任务、关闭连接）。
    /// </summary>
    ValueTask StopAsync(CancellationToken cancellationToken);
}

