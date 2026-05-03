namespace Mihira.Connections.Abstractions;

/// <summary>
/// 连接池抽象（单例模式：Host 注入并确保线程安全）。
/// </summary>
public interface IConnectionPool
{
    ValueTask<PooledConnection> RentAsync(ConnectionKey key, CancellationToken cancellationToken);
}

public sealed record ConnectionKey(string Host, int Port, string Network);

public sealed class PooledConnection : IAsyncDisposable
{
    public required Stream Stream { get; init; }

    public ValueTask DisposeAsync()
    {
        Stream.Dispose();
        return ValueTask.CompletedTask;
    }
}

