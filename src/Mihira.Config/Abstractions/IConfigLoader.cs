using Mihira.Core.Config;

namespace Mihira.Config.Abstractions;

/// <summary>
/// 配置加载器（适配器模式：兼容 Mihomo 配置格式）。
/// </summary>
public interface IConfigLoader
{
    /// <summary>
    /// 从文本解析配置并返回快照。
    /// </summary>
    IConfigSnapshot LoadFromText(string rawText, string formatHint);
}

