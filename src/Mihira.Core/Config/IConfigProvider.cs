namespace Mihira.Core.Config;

/// <summary>
/// 配置提供器抽象（配置模块实现；其他模块通过接口读取配置）。
/// </summary>
public interface IConfigProvider
{
    /// <summary>
    /// 获取当前配置快照（返回不可变视图；避免跨线程读写风险）。
    /// </summary>
    IConfigSnapshot GetSnapshot();

    /// <summary>
    /// 配置发生变化事件（观察者模式）。
    /// </summary>
    event EventHandler<ConfigChangedEventArgs>? Changed;
}

/// <summary>
/// 配置快照抽象：只读、线程安全。
/// </summary>
public interface IConfigSnapshot
{
    string RawText { get; }
    string Format { get; }
    DateTimeOffset LoadedAt { get; }
}

/// <summary>
/// 配置变更事件参数。
/// </summary>
public sealed class ConfigChangedEventArgs : EventArgs
{
    public ConfigChangedEventArgs(IConfigSnapshot oldSnapshot, IConfigSnapshot newSnapshot)
    {
        OldSnapshot = oldSnapshot;
        NewSnapshot = newSnapshot;
    }

    public IConfigSnapshot OldSnapshot { get; }
    public IConfigSnapshot NewSnapshot { get; }
}

