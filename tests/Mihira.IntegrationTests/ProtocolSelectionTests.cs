using Mihira.Protocols.Abstractions;
using Mihira.Protocols.Models;
using Mihira.Protocols.Runtime;

namespace Mihira.IntegrationTests;

public sealed class ProtocolSelectionTests
{
    [Xunit.Fact]
    public void Selector_Should_Resolve_Concrete_Outbound_With_Dialer_Chain()
    {
        var catalog = new ProtocolRuntimeCatalog
        {
            Outbounds = new Dictionary<string, OutboundProtocolNode>(StringComparer.OrdinalIgnoreCase)
            {
                ["proxy-a"] = new()
                {
                    Name = "proxy-a",
                    Kind = "socks5",
                    IsBuiltin = false,
                    IsProxyGroup = false,
                    DialerProxy = "dialer-a",
                    Descriptor = new ProtocolDescriptor("socks5", new Dictionary<string, string> { ["name"] = "proxy-a" }),
                    InstantiationPlan = new ProtocolInstantiationPlan
                    {
                        CanInstantiateDirectly = true,
                        RequiresFactory = true,
                        RequiresDialerProxyChain = true,
                        IsTerminalBuiltin = false,
                        FactoryOptions = new Dictionary<string, string>(),
                    },
                },
                ["dialer-a"] = new()
                {
                    Name = "dialer-a",
                    Kind = "direct",
                    IsBuiltin = true,
                    IsProxyGroup = false,
                    DialerProxy = null,
                    Descriptor = new ProtocolDescriptor("direct", new Dictionary<string, string> { ["name"] = "dialer-a" }),
                    InstantiationPlan = new ProtocolInstantiationPlan
                    {
                        CanInstantiateDirectly = false,
                        RequiresFactory = false,
                        RequiresDialerProxyChain = false,
                        IsTerminalBuiltin = true,
                        FactoryOptions = new Dictionary<string, string>(),
                    },
                },
            },
            Groups = new Dictionary<string, ProtocolGroupNode>(StringComparer.OrdinalIgnoreCase),
            SelectionPlan = new ProtocolSelectionPlan
            {
                SupportsBuiltinOutbounds = true,
                SupportsProxyGroups = false,
                SupportsDialerProxyChain = true,
                UsesProtocolDescriptorBridge = true,
            },
            ExecutionPlan = new ProtocolExecutionPlan
            {
                SupportsConnectContextBridge = true,
                SupportsClientServerStreamPairing = true,
                SupportsForwardingPipeline = true,
                SupportsConnectResult = true,
                SupportsBidirectionalRelay = true,
            },
        };

        var result = ProtocolOutboundSelector.Resolve(catalog, "proxy-a");

        Assert.False(result.IsGroup);
        Assert.NotNull(result.Descriptor);
        Assert.Single(result.DialerProxyChain);
        Assert.Equal("dialer-a", result.DialerProxyChain[0]);
    }

    [Xunit.Fact]
    public void Selector_Should_Resolve_Group_Outbound()
    {
        var catalog = new ProtocolRuntimeCatalog
        {
            Outbounds = new Dictionary<string, OutboundProtocolNode>(StringComparer.OrdinalIgnoreCase),
            Groups = new Dictionary<string, ProtocolGroupNode>(StringComparer.OrdinalIgnoreCase)
            {
                ["group-a"] = new()
                {
                    Name = "group-a",
                    Type = "select",
                    Proxies = ["proxy-a"],
                    Providers = [],
                },
            },
            SelectionPlan = new ProtocolSelectionPlan
            {
                SupportsBuiltinOutbounds = true,
                SupportsProxyGroups = true,
                SupportsDialerProxyChain = false,
                UsesProtocolDescriptorBridge = true,
            },
            ExecutionPlan = new ProtocolExecutionPlan
            {
                SupportsConnectContextBridge = true,
                SupportsClientServerStreamPairing = true,
                SupportsForwardingPipeline = true,
                SupportsConnectResult = true,
                SupportsBidirectionalRelay = true,
            },
        };

        var result = ProtocolOutboundSelector.Resolve(catalog, "group-a");

        Assert.True(result.IsGroup);
        Assert.NotNull(result.Group);
        Assert.Null(result.Descriptor);
    }

    [Xunit.Fact]
    public void Registry_Should_Create_Protocol_By_Type()
    {
        var registry = new ProtocolFactoryRegistry();
        registry.Register("socks5", new TestFactory());

        var protocol = registry.Create(
            new ProtocolDescriptor("socks5", new Dictionary<string, string>()),
            new TestLogger());

        Assert.Equal("test-protocol", protocol.Name);
    }

    private sealed class TestFactory : IProtocolFactory
    {
        public IProxyProtocol Create(ProtocolDescriptor descriptor, Mihira.Core.Logging.IMihiraLogger logger)
            => new TestProtocol();
    }

    private sealed class TestProtocol : IProxyProtocol
    {
        public string Name => "test-protocol";

        public ValueTask<ProtocolConnectResult> ConnectAsync(ProtocolConnectContext context, CancellationToken cancellationToken)
            => ValueTask.FromResult(new ProtocolConnectResult
            {
                Connected = true,
                SupportsUdpRelay = false,
                ServerStream = context.ServerStream ?? Stream.Null,
            });
    }

    private sealed class TestLogger : Mihira.Core.Logging.IMihiraLogger
    {
        public void Trace(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Debug(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Information(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Warning(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Error(string message, Exception? exception = null, IReadOnlyDictionary<string, object?>? fields = null) { }
    }
}
