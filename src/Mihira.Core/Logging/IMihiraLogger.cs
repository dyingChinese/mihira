namespace Mihira.Core.Logging;

/// <summary>
/// 依赖隔离用日志抽象。
/// <para>
/// 约束：除 Host/适配层外，任何模块不得直接引用 Microsoft.Extensions.Logging 等第三方日志类型；
/// 模块内仅依赖本抽象，由 Host 通过适配器桥接到具体日志框架。
/// </para>
/// </summary>
public interface IMihiraLogger
{
    void Trace(string message, IReadOnlyDictionary<string, object?>? fields = null);
    void Debug(string message, IReadOnlyDictionary<string, object?>? fields = null);
    void Information(string message, IReadOnlyDictionary<string, object?>? fields = null);
    void Warning(string message, IReadOnlyDictionary<string, object?>? fields = null);
    void Error(string message, Exception? exception = null, IReadOnlyDictionary<string, object?>? fields = null);
}

