using System.Net.Sockets;

namespace Mihira.Protocols.Runtime;

internal static class TcpHelpers
{
    public static async ValueTask<NetworkStream> ConnectTcpAsync(string host, int port, CancellationToken cancellationToken)
    {
        var client = new TcpClient();
        await client.ConnectAsync(host, port, cancellationToken);
        return client.GetStream();
    }

    public static async ValueTask ReadExactAsync(Stream stream, byte[] buffer, int length, CancellationToken cancellationToken)
    {
        var offset = 0;
        while (offset < length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, length - offset), cancellationToken);
            if (read <= 0)
            {
                throw new IOException("unexpected end of stream");
            }
            offset += read;
        }
    }
}

