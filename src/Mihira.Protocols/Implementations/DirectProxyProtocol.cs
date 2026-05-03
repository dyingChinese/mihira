using Mihira.Protocols.Abstractions;

namespace Mihira.Protocols.Implementations;

public sealed class DirectProxyProtocol : IProxyProtocol
{
    public string Name => "direct";

    public async ValueTask<ProtocolConnectResult> ConnectAsync(ProtocolConnectContext context, CancellationToken cancellationToken)
    {
        var stream = await context.ConnectToAsync(context.TargetHost, context.TargetPort, cancellationToken);
        return new ProtocolConnectResult
        {
            Connected = true,
            SupportsUdpRelay = false,
            ServerStream = stream,
            Attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["via"] = "direct",
            },
        };
    }
}
