using Mihira.Protocols.Abstractions;
using Mihira.Protocols.Runtime;
using Mihira.Core.Observability;

namespace Mihira.IntegrationTests;

public sealed class ProtocolForwardingTests
{
    [Xunit.Fact]
    public async Task Forwarder_Should_Accept_ConnectContext_And_Result()
    {
        using var client = new MemoryStream();
        using var server = new MemoryStream();

        var connectContext = new ProtocolConnectContext
        {
            TargetHost = "example.com",
            TargetPort = 443,
            ClientStream = client,
            ServerStream = server,
        };

        var connectResult = new ProtocolConnectResult
        {
            Connected = true,
            SupportsUdpRelay = false,
            ServerStream = server,
        };

        var forwarder = new TestForwarder();
        await forwarder.ForwardAsync(
            new ProtocolForwardContext
            {
                ConnectContext = connectContext,
                ConnectResult = connectResult,
            },
            CancellationToken.None);

        Assert.True(forwarder.Called);
    }

    [Xunit.Fact]
    public async Task BidirectionalForwarder_Should_Dispose_Server_Stream_On_Completion()
    {
        await using var client = new MemoryStream();
        var server = new TrackingStream();
        var sink = new RecordingEventSink();

        var forwarder = new BidirectionalStreamForwarder(sink);
        await forwarder.ForwardAsync(
            new ProtocolForwardContext
            {
                TraceId = "trace-forward",
                Attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["stage"] = "forward",
                },
                ConnectContext = new ProtocolConnectContext
                {
                    TraceId = "trace-forward",
                    TargetHost = "example.com",
                    TargetPort = 443,
                    ClientStream = client,
                    ServerStream = server,
                },
                ConnectResult = new ProtocolConnectResult
                {
                    TraceId = "trace-forward",
                    Connected = true,
                    SupportsUdpRelay = false,
                    ServerStream = server,
                },
            },
            CancellationToken.None);

        Assert.True(server.Disposed);
        Assert.Contains(RuntimeEventNames.ForwardStarted, sink.EventNames);
        Assert.Contains(RuntimeEventNames.ForwardCompleted, sink.EventNames);
        Assert.Equal(1, forwarder.State.ForwardCount);
        Assert.Equal(1, forwarder.State.CompletedCount);
        Assert.Equal(0, forwarder.State.FailedCount);
        Assert.Equal("trace-forward", forwarder.State.LastTraceId);
        Assert.Equal("example.com", forwarder.State.LastTargetHost);
        Assert.Equal(443, forwarder.State.LastTargetPort);
    }

    [Xunit.Fact]
    public async Task BidirectionalForwarder_Should_Record_Runtime_State_On_Failure()
    {
        await using var client = new ThrowingReadStream();
        var server = new TrackingStream();
        var sink = new RecordingEventSink();
        var forwarder = new BidirectionalStreamForwarder(sink);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await forwarder.ForwardAsync(
                new ProtocolForwardContext
                {
                    TraceId = "trace-forward-fail",
                    ConnectContext = new ProtocolConnectContext
                    {
                        TraceId = "trace-forward-fail",
                        TargetHost = "example.com",
                        TargetPort = 8443,
                        ClientStream = client,
                        ServerStream = server,
                    },
                    ConnectResult = new ProtocolConnectResult
                    {
                        TraceId = "trace-forward-fail",
                        Connected = true,
                        SupportsUdpRelay = false,
                        ServerStream = server,
                    },
                },
                CancellationToken.None));

        Assert.Equal(1, forwarder.State.ForwardCount);
        Assert.Equal(0, forwarder.State.CompletedCount);
        Assert.Equal(1, forwarder.State.FailedCount);
        Assert.Equal("trace-forward-fail", forwarder.State.LastTraceId);
        Assert.Equal("example.com", forwarder.State.LastTargetHost);
        Assert.Equal(8443, forwarder.State.LastTargetPort);
        Assert.Equal("InvalidOperationException", forwarder.State.LastErrorType);
        Assert.Contains(RuntimeEventNames.ForwardFailed, sink.EventNames);
    }

    private sealed class TestForwarder : IProtocolForwarder
    {
        public bool Called { get; private set; }

        public ValueTask ForwardAsync(ProtocolForwardContext context, CancellationToken cancellationToken)
        {
            Called = context.ConnectResult.Connected && context.ConnectContext.TargetPort == 443;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class TrackingStream : MemoryStream
    {
        public bool Disposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }

        public override ValueTask DisposeAsync()
        {
            Disposed = true;
            return base.DisposeAsync();
        }
    }

    private sealed class ThrowingReadStream : MemoryStream
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => ValueTask.FromException<int>(new InvalidOperationException("read failed"));
    }

    private sealed class RecordingEventSink : IRuntimeEventSink
    {
        private readonly List<RuntimeEvent> _events = [];

        public IReadOnlyList<string> EventNames => _events.Select(e => e.Name).ToList();

        public void Publish(RuntimeEvent runtimeEvent)
        {
            _events.Add(runtimeEvent);
        }
    }
}
