using Mihira.Network.Abstractions;
using Mihira.Network.Runtime;

namespace Mihira.IntegrationTests;

public sealed class ProtocolConnectContextBridgeTests
{
    [Xunit.Fact]
    public void Bridge_Should_Create_ProtocolConnectContext_From_DispatchRequest()
    {
        using var client = new MemoryStream();
        using var server = new MemoryStream();

        var request = new DispatchRequest
        {
            SourceTag = "mixed-main",
            DestinationHost = "example.com",
            DestinationPort = 443,
            ClientStream = client,
            SelectedProtocol = null,
        };

        var context = ProtocolConnectContextBridge.Create(request, server);

        Assert.Equal("example.com", context.TargetHost);
        Assert.Equal(443, context.TargetPort);
        Assert.Same(client, context.ClientStream);
        Assert.Same(server, context.ServerStream);
    }
}

