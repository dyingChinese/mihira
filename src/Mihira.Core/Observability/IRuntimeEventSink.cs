namespace Mihira.Core.Observability;

/// <summary>
/// 统一运行期事件接收器。
/// </summary>
public interface IRuntimeEventSink
{
    void Publish(RuntimeEvent runtimeEvent);
}

public sealed class RuntimeEvent
{
    public required string Name { get; init; }
    public string? TraceId { get; init; }
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
    public IReadOnlyDictionary<string, string>? Attributes { get; init; }
}

public sealed class NullRuntimeEventSink : IRuntimeEventSink
{
    public static NullRuntimeEventSink Instance { get; } = new();

    private NullRuntimeEventSink()
    {
    }

    public void Publish(RuntimeEvent runtimeEvent)
    {
    }
}

