using Mihira.Protocols.Abstractions;
using Mihira.Core.Observability;

namespace Mihira.Protocols.Runtime;

/// <summary>
/// 最小双向转发器。
/// </summary>
public sealed class BidirectionalStreamForwarder : IProtocolForwarder
{
    private readonly IRuntimeEventSink _eventSink;

    public BidirectionalStreamForwarder(IRuntimeEventSink? eventSink = null)
    {
        _eventSink = eventSink ?? NullRuntimeEventSink.Instance;
    }

    public ProtocolForwarderRuntimeState State { get; } = new();

    public async ValueTask ForwardAsync(ProtocolForwardContext context, CancellationToken cancellationToken)
    {
        var client = context.ConnectContext.ClientStream;
        var server = context.ConnectResult.ServerStream;
        State.RecordStarted(context.TraceId, context.ConnectContext.TargetHost, context.ConnectContext.TargetPort);

        Exception? forwardingError = null;
        _eventSink.Publish(new RuntimeEvent
        {
            Name = RuntimeEventNames.ForwardStarted,
            TraceId = context.TraceId,
            Attributes = context.Attributes,
        });
        try
        {
            var upstream = PumpAsync(client, server, cancellationToken);
            var downstream = PumpAsync(server, client, cancellationToken);
            var completed = await Task.WhenAny(upstream, downstream);

            await completed;

            try
            {
                await Task.WhenAll(upstream, downstream);
            }
            catch (Exception ex)
            {
                forwardingError ??= ex;
            }
        }
        catch (OperationCanceledException)
        {
            State.RecordCancelled();
            _eventSink.Publish(new RuntimeEvent
            {
                Name = RuntimeEventNames.ForwardCancelled,
                TraceId = context.TraceId,
                Attributes = context.Attributes,
            });
            throw;
        }
        catch (Exception ex)
        {
            State.RecordFailed(ex);
            forwardingError = ex;
            _eventSink.Publish(new RuntimeEvent
            {
                Name = RuntimeEventNames.ForwardFailed,
                TraceId = context.TraceId,
                Attributes = MergeAttributes(
                    context.Attributes,
                    new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        [RuntimeEventAttributeKeys.ErrorType] = ex.GetType().Name,
                    }),
            });
            throw;
        }
        finally
        {
            await DisposeCompletionStreamsAsync(context);
        }

        if (forwardingError is not null)
        {
            throw forwardingError;
        }

        _eventSink.Publish(new RuntimeEvent
        {
            Name = RuntimeEventNames.ForwardCompleted,
            TraceId = context.TraceId,
            Attributes = context.Attributes,
        });
        State.RecordCompleted();
    }

    private static async Task PumpAsync(Stream source, Stream destination, CancellationToken cancellationToken)
    {
        var buffer = new byte[16 * 1024];
        while (true)
        {
            var read = await source.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
            if (read <= 0)
            {
                break;
            }

            await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            await destination.FlushAsync(cancellationToken);
        }
    }

    private static async ValueTask DisposeCompletionStreamsAsync(ProtocolForwardContext context)
    {
        if (context.ConnectResult.DisposeServerStreamOnCompletion)
        {
            await DisposeStreamAsync(context.ConnectResult.ServerStream);
        }

        if (context.ConnectResult.DisposeClientStreamOnCompletion)
        {
            await DisposeStreamAsync(context.ConnectContext.ClientStream);
        }
    }

    private static ValueTask DisposeStreamAsync(Stream stream)
    {
        if (stream is IAsyncDisposable asyncDisposable)
        {
            return asyncDisposable.DisposeAsync();
        }

        stream.Dispose();
        return ValueTask.CompletedTask;
    }

    private static IReadOnlyDictionary<string, string> MergeAttributes(
        IReadOnlyDictionary<string, string>? left,
        IReadOnlyDictionary<string, string>? right)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (left is not null)
        {
            foreach (var (key, value) in left)
            {
                result[key] = value;
            }
        }

        if (right is not null)
        {
            foreach (var (key, value) in right)
            {
                result[key] = value;
            }
        }

        return result;
    }
}
