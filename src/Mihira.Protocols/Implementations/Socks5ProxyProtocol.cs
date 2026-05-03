using System.Text;
using System.Globalization;
using Mihira.Protocols.Abstractions;

namespace Mihira.Protocols.Implementations;

public sealed class Socks5ProxyProtocol : IProxyProtocol
{
    private readonly ProtocolDescriptor _descriptor;

    public Socks5ProxyProtocol(ProtocolDescriptor descriptor)
    {
        _descriptor = descriptor;
    }

    public string Name => "socks5";

    public async ValueTask<ProtocolConnectResult> ConnectAsync(ProtocolConnectContext context, CancellationToken cancellationToken)
    {
        var server = Runtime.ProtocolOptionReader.GetRequiredString(_descriptor, "server");
        var port = Runtime.ProtocolOptionReader.GetRequiredInt(_descriptor, "port");
        var username = Runtime.ProtocolOptionReader.GetOptionalString(_descriptor, "username");
        var password = Runtime.ProtocolOptionReader.GetOptionalString(_descriptor, "password");

        var stream = await context.ConnectToAsync(server, port, cancellationToken);

        var needAuth = !string.IsNullOrEmpty(username) || !string.IsNullOrEmpty(password);
        var greeting = needAuth ? new byte[] { 0x05, 0x01, 0x02 } : new byte[] { 0x05, 0x01, 0x00 };
        await stream.WriteAsync(greeting, cancellationToken);

        var response = new byte[2];
        await Runtime.TcpHelpers.ReadExactAsync(stream, response, 2, cancellationToken);
        if (response[0] != 0x05)
        {
            throw new IOException("invalid socks5 version");
        }

        if (response[1] == 0x02)
        {
            username ??= string.Empty;
            password ??= string.Empty;
            var userBytes = Encoding.UTF8.GetBytes(username);
            var passBytes = Encoding.UTF8.GetBytes(password);
            var authRequest = new byte[3 + userBytes.Length + passBytes.Length];
            authRequest[0] = 0x01;
            authRequest[1] = (byte)userBytes.Length;
            userBytes.CopyTo(authRequest, 2);
            authRequest[2 + userBytes.Length] = (byte)passBytes.Length;
            passBytes.CopyTo(authRequest, 3 + userBytes.Length);
            await stream.WriteAsync(authRequest, cancellationToken);

            var authResponse = new byte[2];
            await Runtime.TcpHelpers.ReadExactAsync(stream, authResponse, 2, cancellationToken);
            if (authResponse[1] != 0x00)
            {
                throw new IOException("socks5 authentication failed");
            }
        }
        else if (response[1] != 0x00)
        {
            throw new IOException("socks5 method negotiation failed");
        }

        var hostBytes = Encoding.ASCII.GetBytes(context.TargetHost);
        var request = new byte[7 + hostBytes.Length];
        request[0] = 0x05;
        request[1] = 0x01;
        request[2] = 0x00;
        request[3] = 0x03;
        request[4] = (byte)hostBytes.Length;
        hostBytes.CopyTo(request, 5);
        request[^2] = (byte)((context.TargetPort >> 8) & 0xff);
        request[^1] = (byte)(context.TargetPort & 0xff);
        await stream.WriteAsync(request, cancellationToken);

        var head = new byte[4];
        await Runtime.TcpHelpers.ReadExactAsync(stream, head, 4, cancellationToken);
        if (head[1] != 0x00)
        {
            throw new IOException($"socks5 connect failed: {head[1]}");
        }

        var addrType = head[3];
        var remaining = addrType switch
        {
            0x01 => 4 + 2,
            0x04 => 16 + 2,
            0x03 => await ReadDomainLengthAsync(stream, cancellationToken) + 2,
            _ => throw new IOException("unsupported socks5 address type"),
        };
        var discard = new byte[remaining];
        await Runtime.TcpHelpers.ReadExactAsync(stream, discard, remaining, cancellationToken);

        return new ProtocolConnectResult
        {
            Connected = true,
            SupportsUdpRelay = false,
            ServerStream = stream,
            Attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["via"] = "socks5",
                ["proxy-server"] = server,
                ["proxy-port"] = port.ToString(CultureInfo.InvariantCulture),
            },
        };
    }

    private static async Task<int> ReadDomainLengthAsync(Stream stream, CancellationToken cancellationToken)
    {
        var b = new byte[1];
        await Runtime.TcpHelpers.ReadExactAsync(stream, b, 1, cancellationToken);
        return b[0] + 1;
    }
}
