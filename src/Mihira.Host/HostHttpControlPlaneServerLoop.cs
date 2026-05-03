using System.Threading.Channels;

namespace Mihira.Host;

internal sealed class HostHttpControlPlaneServerLoop : IAsyncDisposable
{
    private readonly object _gate = new();
    private Channel<HostHttpControlPlaneExchange>? _channel;
    private Task? _loopTask;

    public bool IsRunning
    {
        get
        {
            lock (_gate)
            {
                return _channel is not null;
            }
        }
    }

    public ValueTask StartAsync(
        Func<HostHttpControlPlaneRequest, CancellationToken, ValueTask<HostHttpControlPlaneResponse>> handler,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            if (_channel is not null)
            {
                return ValueTask.CompletedTask;
            }

            _channel = Channel.CreateUnbounded<HostHttpControlPlaneExchange>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false,
            });
            _loopTask = RunLoopAsync(_channel.Reader, handler);
        }

        return ValueTask.CompletedTask;
    }

    public async ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Task? loopTask;
        lock (_gate)
        {
            if (_channel is null)
            {
                return;
            }

            _channel.Writer.TryComplete();
            loopTask = _loopTask;
            _channel = null;
            _loopTask = null;
        }

        if (loopTask is not null)
        {
            await loopTask;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync(CancellationToken.None);
    }

    public async ValueTask<HostHttpControlPlaneResponse> SendAsync(
        HostHttpControlPlaneRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ChannelWriter<HostHttpControlPlaneExchange>? writer;
        lock (_gate)
        {
            writer = _channel?.Writer;
        }

        if (writer is null)
        {
            return CreateUnavailableResponse();
        }

        var exchange = new HostHttpControlPlaneExchange(request);
        try
        {
            await writer.WriteAsync(exchange, cancellationToken);
        }
        catch (ChannelClosedException)
        {
            return CreateUnavailableResponse();
        }

        using var cancellationRegistration = cancellationToken.Register(static state =>
        {
            var completion = (TaskCompletionSource<HostHttpControlPlaneResponse>)state!;
            completion.TrySetCanceled();
        }, exchange.Completion);

        return await exchange.Completion.Task;
    }

    private static async Task RunLoopAsync(
        ChannelReader<HostHttpControlPlaneExchange> reader,
        Func<HostHttpControlPlaneRequest, CancellationToken, ValueTask<HostHttpControlPlaneResponse>> handler)
    {
        await foreach (var exchange in reader.ReadAllAsync())
        {
            try
            {
                var response = await handler(exchange.Request, CancellationToken.None);
                exchange.Completion.TrySetResult(response);
            }
            catch (Exception ex)
            {
                exchange.Completion.TrySetResult(new HostHttpControlPlaneResponse
                {
                    StatusCode = 500,
                    ContentType = "text/plain; charset=utf-8",
                    Body = $"Internal Server Error: {ex.Message}",
                });
            }
        }
    }

    private static HostHttpControlPlaneResponse CreateUnavailableResponse()
    {
        return new HostHttpControlPlaneResponse
        {
            StatusCode = 503,
            ContentType = "text/plain; charset=utf-8",
            Body = "HTTP control plane listener is not running",
        };
    }
}

internal sealed class HostHttpControlPlaneExchange
{
    public HostHttpControlPlaneExchange(HostHttpControlPlaneRequest request)
    {
        Request = request;
        Completion = new TaskCompletionSource<HostHttpControlPlaneResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public HostHttpControlPlaneRequest Request { get; }
    public TaskCompletionSource<HostHttpControlPlaneResponse> Completion { get; }
}

