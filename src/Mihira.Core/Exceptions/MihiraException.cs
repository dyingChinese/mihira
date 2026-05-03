namespace Mihira.Core.Exceptions;

/// <summary>
/// Mihira 全局业务异常基类（禁止抛出未捕获异常；必须携带上下文与可诊断信息）。
/// </summary>
public abstract class MihiraException : Exception
{
    /// <summary>
    /// 可机器处理的错误码（建议：模块前缀 + 数值，如 RULES_0001）。
    /// </summary>
    public string ErrorCode { get; }

    /// <summary>
    /// 结构化上下文信息（便于日志/监控/排障）。
    /// </summary>
    public IReadOnlyDictionary<string, object?> Context { get; }

    protected MihiraException(
        string errorCode,
        string message,
        IReadOnlyDictionary<string, object?>? context = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
        Context = context ?? new Dictionary<string, object?>();
    }
}

