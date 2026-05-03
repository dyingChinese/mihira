namespace Mihira.Network.Runtime;

public sealed class NetworkDispatchState
{
    private long _dispatchCount;
    private long _completedCount;
    private long _failedCount;
    private long _cancelledCount;

    public long DispatchCount => Interlocked.Read(ref _dispatchCount);

    public long CompletedCount => Interlocked.Read(ref _completedCount);

    public long FailedCount => Interlocked.Read(ref _failedCount);

    public long CancelledCount => Interlocked.Read(ref _cancelledCount);

    public DateTimeOffset? StartedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public DateTimeOffset? FailedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public string? LastTraceId { get; private set; }

    public string? LastSourceTag { get; private set; }

    public string? LastDestinationHost { get; private set; }

    public int? LastDestinationPort { get; private set; }

    public string? LastSelectedOutboundName { get; private set; }

    public string? LastProtocolType { get; private set; }

    public string? LastGroupName { get; private set; }

    public string? LastErrorType { get; private set; }

    public void RecordStarted(
        string? traceId,
        string sourceTag,
        string destinationHost,
        int destinationPort,
        string? selectedOutboundName,
        string? protocolType,
        string? groupName)
    {
        Interlocked.Increment(ref _dispatchCount);
        StartedAt = DateTimeOffset.UtcNow;
        LastTraceId = traceId;
        LastSourceTag = sourceTag;
        LastDestinationHost = destinationHost;
        LastDestinationPort = destinationPort;
        LastSelectedOutboundName = selectedOutboundName;
        LastProtocolType = protocolType;
        LastGroupName = groupName;
        LastErrorType = null;
    }

    public void RecordCompleted()
    {
        Interlocked.Increment(ref _completedCount);
        CompletedAt = DateTimeOffset.UtcNow;
    }

    public void RecordFailed(Exception exception)
    {
        Interlocked.Increment(ref _failedCount);
        FailedAt = DateTimeOffset.UtcNow;
        LastErrorType = exception.GetType().Name;
    }

    public void RecordCancelled()
    {
        Interlocked.Increment(ref _cancelledCount);
        CancelledAt = DateTimeOffset.UtcNow;
    }
}

