namespace Mihira.Host;

internal sealed class HostHttpControlPlaneRuntimeShell : IAsyncDisposable
{
    private readonly HostHttpControlPlaneListener _listener;
    private readonly HostHttpSocketAcceptorPlaceholder _acceptor;
    private bool _started;

    public HostHttpControlPlaneRuntimeShell(
        HostHttpControlPlaneListener listener,
        HostHttpSocketAcceptorPlaceholder? acceptor = null)
    {
        _listener = listener;
        _acceptor = acceptor ?? new HostHttpSocketAcceptorPlaceholder();
    }

    public string Name => _listener.Name;
    public bool IsRunning => _started && _acceptor.IsRunning;

    public async ValueTask StartAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_started)
        {
            return;
        }

        await _acceptor.StartAsync(HandleAcceptedExchangeAsync, cancellationToken);
        _started = true;
    }

    public async ValueTask StopAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_started)
        {
            return;
        }

        _started = false;
        await _acceptor.StopAsync(cancellationToken);
    }

    public ValueTask<HostRawHttpResponse> AcceptAsync(
        HostRawHttpRequest request,
        CancellationToken cancellationToken = default)
        => _acceptor.AcceptAsync(request, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        _started = false;
        await _acceptor.DisposeAsync();
    }

    private async ValueTask HandleAcceptedExchangeAsync(
        HostRawHttpExchange exchange,
        CancellationToken cancellationToken)
    {
        _ = await HostHttpTransportBridge.ProcessAsync(exchange, _listener, cancellationToken);
    }
}
