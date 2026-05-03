using Mihira.Core.Exceptions;

namespace Mihira.Config.Exceptions;

/// <summary>
/// 配置模块异常基类。
/// </summary>
public sealed class MihiraConfigException : MihiraException
{
    public MihiraConfigException(
        string errorCode,
        string message,
        IReadOnlyDictionary<string, object?>? context = null,
        Exception? innerException = null)
        : base(errorCode, message, context, innerException)
    {
    }
}

