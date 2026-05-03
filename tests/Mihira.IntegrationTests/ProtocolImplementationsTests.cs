using System.Net;
using System.Net.Sockets;
using System.Text;
using Mihira.Core.Logging;
using Mihira.Protocols.Abstractions;
using Mihira.Protocols.Runtime;

namespace Mihira.IntegrationTests;

public sealed class ProtocolImplementationsTests
{
    [Xunit.Fact]
    public async Task Direct_Protocol_Should_Connect_To_Target_Server()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var acceptTask = listener.AcceptTcpClientAsync();

        var protocol = new DefaultProtocolFactory().Create(
            new ProtocolDescriptor("direct", new Dictionary<string, string>()),
            new TestLogger());

        var result = await protocol.ConnectAsync(
            new ProtocolConnectContext
            {
                TargetHost = "127.0.0.1",
                TargetPort = port,
                ClientStream = Stream.Null,
                ServerStream = null,
            },
            CancellationToken.None);

        using var accepted = await acceptTask;

        Assert.True(result.Connected);
        Assert.NotNull(result.ServerStream);
    }

    [Xunit.Fact]
    public async Task Socks5_Protocol_Should_Complete_Minimal_Handshake()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var serverTask = RunFakeSocks5ServerAsync(listener);

        var protocol = new DefaultProtocolFactory().Create(
            new ProtocolDescriptor("socks5", new Dictionary<string, string>
            {
                ["server"] = "127.0.0.1",
                ["port"] = port.ToString(),
            }),
            new TestLogger());

        var result = await protocol.ConnectAsync(
            new ProtocolConnectContext
            {
                TargetHost = "example.com",
                TargetPort = 443,
                ClientStream = Stream.Null,
                ServerStream = null,
            },
            CancellationToken.None);

        await serverTask;

        Assert.True(result.Connected);
        Assert.Equal("socks5", result.Attributes!["via"]);
    }

    [Xunit.Fact]
    public async Task Http_Connect_Protocol_Should_Complete_Minimal_Handshake()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var serverTask = RunFakeHttpConnectServerAsync(listener);

        var protocol = new DefaultProtocolFactory().Create(
            new ProtocolDescriptor("http", new Dictionary<string, string>
            {
                ["server"] = "127.0.0.1",
                ["port"] = port.ToString(),
            }),
            new TestLogger());

        var result = await protocol.ConnectAsync(
            new ProtocolConnectContext
            {
                TargetHost = "example.com",
                TargetPort = 443,
                ClientStream = Stream.Null,
                ServerStream = null,
            },
            CancellationToken.None);

        await serverTask;

        Assert.True(result.Connected);
        Assert.Equal("http-connect", result.Attributes!["via"]);
    }

    [Xunit.Fact]
    public void DefaultProtocolFactory_Should_Record_Runtime_State_On_Create_And_Failure()
    {
        var factory = new DefaultProtocolFactory();

        var protocol = factory.Create(
            new ProtocolDescriptor("direct", new Dictionary<string, string>()),
            new TestLogger());

        Assert.Equal("direct", protocol.Name);
        Assert.Equal(1, factory.State.CreateCount);
        Assert.Equal(0, factory.State.FailureCount);
        Assert.Equal("direct", factory.State.LastProtocolType);
        Assert.Equal("direct", factory.State.LastProtocolName);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            factory.Create(
                new ProtocolDescriptor("unsupported-x", new Dictionary<string, string>()),
                new TestLogger()));

        Assert.Contains("Unsupported protocol type", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, factory.State.CreateCount);
        Assert.Equal(1, factory.State.FailureCount);
        Assert.Equal("unsupported-x", factory.State.LastProtocolType);
        Assert.Equal("InvalidOperationException", factory.State.LastErrorType);
    }

    private static async Task RunFakeSocks5ServerAsync(TcpListener listener)
    {
        using var client = await listener.AcceptTcpClientAsync();
        using var stream = client.GetStream();

        var greeting = new byte[3];
        await ReadExactAsync(stream, greeting, 3);
        await stream.WriteAsync(new byte[] { 0x05, 0x00 });

        var header = new byte[5];
        await ReadExactAsync(stream, header, 5);
        var domainLen = header[4];
        var tail = new byte[domainLen + 2];
        await ReadExactAsync(stream, tail, tail.Length);

        var response = new byte[] { 0x05, 0x00, 0x00, 0x01, 127, 0, 0, 1, 0x1F, 0x90 };
        await stream.WriteAsync(response);
    }

    private static async Task RunFakeHttpConnectServerAsync(TcpListener listener)
    {
        using var client = await listener.AcceptTcpClientAsync();
        using var stream = client.GetStream();

        var request = await ReadHeadersAsync(stream);
        Assert.Contains("CONNECT example.com:443 HTTP/1.1", request, StringComparison.Ordinal);

        var response = Encoding.ASCII.GetBytes("HTTP/1.1 200 Connection Established\r\n\r\n");
        await stream.WriteAsync(response);
    }

    private static async Task ReadExactAsync(Stream stream, byte[] buffer, int length)
    {
        var offset = 0;
        while (offset < length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, length - offset));
            if (read <= 0)
            {
                throw new IOException("unexpected end of stream");
            }
            offset += read;
        }
    }

    private static async Task<string> ReadHeadersAsync(Stream stream)
    {
        var bytes = new List<byte>();
        var one = new byte[1];
        while (true)
        {
            await ReadExactAsync(stream, one, 1);
            bytes.Add(one[0]);
            var count = bytes.Count;
            if (count >= 4
                && bytes[count - 4] == '\r'
                && bytes[count - 3] == '\n'
                && bytes[count - 2] == '\r'
                && bytes[count - 1] == '\n')
            {
                break;
            }
        }

        return Encoding.ASCII.GetString(bytes.ToArray());
    }

    private sealed class TestLogger : IMihiraLogger
    {
        public void Trace(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Debug(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Information(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Warning(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Error(string message, Exception? exception = null, IReadOnlyDictionary<string, object?>? fields = null) { }
    }
}
