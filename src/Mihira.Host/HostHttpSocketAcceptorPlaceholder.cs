using System.Threading.Channels;

namespace Mihira.Host;

internal sealed class HostHttpSocketAcceptorPlaceholder : IAsyncDisposable
{
    private readonly object _gate = new();
    private Channel<HostHttpAcceptedExchange>? _channel;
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
        Func<HostRawHttpExchange, CancellationToken, ValueTask> exchangeHandler,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            if (_channel is not null)
            {
                return ValueTask.CompletedTask;
            }

            _channel = Channel.CreateUnbounded<HostHttpAcceptedExchange>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false,
            });
            _loopTask = RunLoopAsync(_channel.Reader, exchangeHandler);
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

    public async ValueTask<HostRawHttpResponse> AcceptAsync(
        HostRawHttpRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ChannelWriter<HostHttpAcceptedExchange>? writer;
        lock (_gate)
        {
            writer = _channel?.Writer;
        }

        if (writer is null)
        {
            return CreateUnavailableResponse();
        }

        var accepted = new HostHttpAcceptedExchange(new HostRawHttpExchange
        {
            Request = request,
        });

        try
        {
            await writer.WriteAsync(accepted, cancellationToken);
        }
        catch (ChannelClosedException)
        {
            return CreateUnavailableResponse();
        }

        using var cancellationRegistration = cancellationToken.Register(static state =>
        {
            var completion = (TaskCompletionSource<HostRawHttpResponse>)state!;
            completion.TrySetCanceled();
        }, accepted.Completion);

        return await accepted.Completion.Task;
    }

    private static async Task RunLoopAsync(
        ChannelReader<HostHttpAcceptedExchange> reader,
        Func<HostRawHttpExchange, CancellationToken, ValueTask> exchangeHandler)
    {
        await foreach (var accepted in reader.ReadAllAsync())
        {
            try
            {
                await exchangeHandler(accepted.Exchange, CancellationToken.None);
                accepted.Completion.TrySetResult(accepted.Exchange.Response ?? new HostRawHttpResponse
                {
                    StatusCode = 500,
                    ContentType = "text/plain; charset=utf-8",
                    Body = "Internal Server Error: no response written",
                });
            }
            catch (Exception ex)
            {
                accepted.Completion.TrySetResult(new HostRawHttpResponse
                {
                    StatusCode = 500,
                    ContentType = "text/plain; charset=utf-8",
                    Body = $"Internal Server Error: {ex.Message}",
                });
            }
        }
    }

    private static HostRawHttpResponse CreateUnavailableResponse()
    {
        return new HostRawHttpResponse
        {
            StatusCode = 503,
            ContentType = "text/plain; charset=utf-8",
            Body = "HTTP socket acceptor is not running",
        };
    }
}

internal sealed class HostHttpAcceptedExchange
{
    public HostHttpAcceptedExchange(HostRawHttpExchange exchange)
    {
        Exchange = exchange;
        Completion = new TaskCompletionSource<HostRawHttpResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public HostRawHttpExchange Exchange { get; }
    public TaskCompletionSource<HostRawHttpResponse> Completion { get; }
}

