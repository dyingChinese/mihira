namespace Mihira.Protocols.Runtime;

public sealed class ProtocolFactoryRuntimeState
{
    private long _createCount;
    private long _failureCount;

    public long CreateCount => Interlocked.Read(ref _createCount);

    public long FailureCount => Interlocked.Read(ref _failureCount);

    public DateTimeOffset? LastCreatedAt { get; private set; }

    public DateTimeOffset? LastFailedAt { get; private set; }

    public string? LastProtocolType { get; private set; }

    public string? LastProtocolName { get; private set; }

    public string? LastErrorType { get; private set; }

    public void RecordCreated(string protocolType, string protocolName)
    {
        Interlocked.Increment(ref _createCount);
        LastCreatedAt = DateTimeOffset.UtcNow;
        LastProtocolType = protocolType;
        LastProtocolName = protocolName;
        LastErrorType = null;
    }

    public void RecordFailed(string protocolType, Exception exception)
    {
        Interlocked.Increment(ref _failureCount);
        LastFailedAt = DateTimeOffset.UtcNow;
        LastProtocolType = protocolType;
        LastErrorType = exception.GetType().Name;
    }
}

public sealed class ProtocolForwarderRuntimeState
{
    private long _forwardCount;
    private long _completedCount;
    private long _failedCount;
    private long _cancelledCount;

    public long ForwardCount => Interlocked.Read(ref _forwardCount);

    public long CompletedCount => Interlocked.Read(ref _completedCount);

    public long FailedCount => Interlocked.Read(ref _failedCount);

    public long CancelledCount => Interlocked.Read(ref _cancelledCount);

    public DateTimeOffset? StartedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public DateTimeOffset? FailedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public string? LastTraceId { get; private set; }

    public string? LastTargetHost { get; private set; }

    public int? LastTargetPort { get; private set; }

    public string? LastErrorType { get; private set; }

    public void RecordStarted(string? traceId, string targetHost, int targetPort)
    {
        Interlocked.Increment(ref _forwardCount);
        StartedAt = DateTimeOffset.UtcNow;
        LastTraceId = traceId;
        LastTargetHost = targetHost;
        LastTargetPort = targetPort;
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

