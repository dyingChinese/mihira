using System.Text;
using Mihira.Protocols.Abstractions;

namespace Mihira.Protocols.Implementations;

public sealed class HttpConnectProxyProtocol : IProxyProtocol
{
    private readonly ProtocolDescriptor _descriptor;

    public HttpConnectProxyProtocol(ProtocolDescriptor descriptor)
    {
        _descriptor = descriptor;
    }

    public string Name => "http-connect";

    public async ValueTask<ProtocolConnectResult> ConnectAsync(ProtocolConnectContext context, CancellationToken cancellationToken)
    {
        var server = Runtime.ProtocolOptionReader.GetRequiredString(_descriptor, "server");
        var port = Runtime.ProtocolOptionReader.GetRequiredInt(_descriptor, "port");
        var username = Runtime.ProtocolOptionReader.GetOptionalString(_descriptor, "username");
        var password = Runtime.ProtocolOptionReader.GetOptionalString(_descriptor, "password");

        var stream = await context.ConnectToAsync(server, port, cancellationToken);

        var builder = new StringBuilder();
        builder.Append($"CONNECT {context.TargetHost}:{context.TargetPort} HTTP/1.1\r\n");
        builder.Append($"Host: {context.TargetHost}:{context.TargetPort}\r\n");
        builder.Append("Proxy-Connection: Keep-Alive\r\n");
        if (!string.IsNullOrEmpty(username) || !string.IsNullOrEmpty(password))
        {
            var token = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));
            builder.Append($"Proxy-Authorization: Basic {token}\r\n");
        }
        builder.Append("\r\n");

        var requestBytes = Encoding.ASCII.GetBytes(builder.ToString());
        await stream.WriteAsync(requestBytes, cancellationToken);

        var responseText = await ReadHeadersAsync(stream, cancellationToken);
        if (!responseText.StartsWith("HTTP/1.1 200", StringComparison.OrdinalIgnoreCase)
            && !responseText.StartsWith("HTTP/1.0 200", StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException($"http connect failed: {responseText.Split("\r\n")[0]}");
        }

        return new ProtocolConnectResult
        {
            Connected = true,
            SupportsUdpRelay = false,
            ServerStream = stream,
            Attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["via"] = "http-connect",
                ["proxy-server"] = server,
                ["proxy-port"] = port.ToString(System.Globalization.CultureInfo.InvariantCulture),
            },
        };
    }

    private static async Task<string> ReadHeadersAsync(Stream stream, CancellationToken cancellationToken)
    {
        var buffer = new List<byte>();
        var one = new byte[1];
        while (true)
        {
            await Runtime.TcpHelpers.ReadExactAsync(stream, one, 1, cancellationToken);
            buffer.Add(one[0]);
            var count = buffer.Count;
            if (count >= 4
                && buffer[count - 4] == '\r'
                && buffer[count - 3] == '\n'
                && buffer[count - 2] == '\r'
                && buffer[count - 1] == '\n')
            {
                break;
            }
        }

        return Encoding.ASCII.GetString(buffer.ToArray());
    }
}
