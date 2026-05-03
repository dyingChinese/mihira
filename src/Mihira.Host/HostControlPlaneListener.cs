namespace Mihira.Host;

internal interface IHostControlPlaneListener : IAsyncDisposable
{
    string Name { get; }

    ValueTask StartAsync(
        Func<HostControlPlaneTransportRequest, CancellationToken, ValueTask<HostControlPlaneTransportResponse>> handler,
        CancellationToken cancellationToken);

    ValueTask StopAsync(CancellationToken cancellationToken);
}

internal sealed class InMemoryHostControlPlaneListener : IHostControlPlaneListener
{
    private readonly object _gate = new();
    private Func<HostControlPlaneTransportRequest, CancellationToken, ValueTask<HostControlPlaneTransportResponse>>? _handler;

    public InMemoryHostControlPlaneListener(string name)
    {
        Name = name;
    }

    public string Name { get; }

    public ValueTask StartAsync(
        Func<HostControlPlaneTransportRequest, CancellationToken, ValueTask<HostControlPlaneTransportResponse>> handler,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            _handler = handler;
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            _handler = null;
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            _handler = null;
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask<HostControlPlaneTransportResponse> SendAsync(
        HostControlPlaneTransportRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Func<HostControlPlaneTransportRequest, CancellationToken, ValueTask<HostControlPlaneTransportResponse>>? handler;
        lock (_gate)
        {
            handler = _handler;
        }

        if (handler is null)
        {
            return ValueTask.FromResult(new HostControlPlaneTransportResponse
            {
                StatusCode = 503,
                ContentType = "text/plain; charset=utf-8",
                Body = "Control plane listener is not running",
            });
        }

        return handler(request, cancellationToken);
    }
}

