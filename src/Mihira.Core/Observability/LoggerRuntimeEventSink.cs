using Mihira.Core.Logging;

namespace Mihira.Core.Observability;

/// <summary>
/// 将运行期事件桥接到 `IMihiraLogger`。
/// </summary>
public sealed class LoggerRuntimeEventSink : IRuntimeEventSink
{
    private readonly IMihiraLogger _logger;

    public LoggerRuntimeEventSink(IMihiraLogger logger)
    {
        _logger = logger;
    }

    public void Publish(RuntimeEvent runtimeEvent)
    {
        var fields = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            [RuntimeEventAttributeKeys.TraceId] = runtimeEvent.TraceId,
            ["eventName"] = runtimeEvent.Name,
            ["occurredAt"] = runtimeEvent.OccurredAt,
        };

        if (runtimeEvent.Attributes is not null)
        {
            foreach (var (key, value) in runtimeEvent.Attributes)
            {
                fields[key] = value;
            }
        }

        _logger.Information($"runtime.event.{runtimeEvent.Name}", fields);
    }
}

