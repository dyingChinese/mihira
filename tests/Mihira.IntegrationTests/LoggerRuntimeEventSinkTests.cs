using Mihira.Core.Logging;
using Mihira.Core.Observability;

namespace Mihira.IntegrationTests;

public sealed class LoggerRuntimeEventSinkTests
{
    [Xunit.Fact]
    public void LoggerRuntimeEventSink_Should_Write_Runtime_Event_To_Logger()
    {
        var logger = new RecordingLogger();
        var sink = new LoggerRuntimeEventSink(logger);

        sink.Publish(new RuntimeEvent
        {
            Name = RuntimeEventNames.DispatchStarted,
            TraceId = "trace-logger",
            Attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [RuntimeEventAttributeKeys.Outbound] = "Proxy-A",
                [RuntimeEventAttributeKeys.Protocol] = "socks5",
            },
        });

        Assert.Equal($"runtime.event.{RuntimeEventNames.DispatchStarted}", logger.Message);
        Assert.NotNull(logger.Fields);
        Assert.Equal("trace-logger", logger.Fields![RuntimeEventAttributeKeys.TraceId]);
        Assert.Equal("Proxy-A", logger.Fields![RuntimeEventAttributeKeys.Outbound]);
        Assert.Equal("socks5", logger.Fields![RuntimeEventAttributeKeys.Protocol]);
    }

    private sealed class RecordingLogger : IMihiraLogger
    {
        public string? Message { get; private set; }
        public IReadOnlyDictionary<string, object?>? Fields { get; private set; }

        public void Trace(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Debug(string message, IReadOnlyDictionary<string, object?>? fields = null) { }

        public void Information(string message, IReadOnlyDictionary<string, object?>? fields = null)
        {
            Message = message;
            Fields = fields;
        }

        public void Warning(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Error(string message, Exception? exception = null, IReadOnlyDictionary<string, object?>? fields = null) { }
    }
}

