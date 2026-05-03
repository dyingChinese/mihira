using Mihira.Protocols.Models;
using Mihira.Protocols.Runtime;
using Mihira.Core.Observability;

namespace Mihira.IntegrationTests;

public sealed class ProtocolGroupSelectorTests
{
    [Xunit.Fact]
    public void Selector_Should_Pick_First_For_Select_Fallback_And_UrlTest()
    {
        var sink = new RecordingEventSink();
        var selector = new DefaultProtocolGroupSelector(eventSink: sink);
        var catalog = CreateCatalog();

        var selectResult = selector.Select(
            new ProtocolGroupNode
            {
                Name = "select-group",
                Type = "select",
                Proxies = ["proxy-a", "proxy-b"],
                Providers = [],
            },
            catalog);

        var fallbackResult = selector.Select(
            new ProtocolGroupNode
            {
                Name = "fallback-group",
                Type = "fallback",
                Proxies = ["proxy-a", "proxy-b"],
                Providers = [],
            },
            catalog);

        var urlTestResult = selector.Select(
            new ProtocolGroupNode
            {
                Name = "url-group",
                Type = "url-test",
                Proxies = ["proxy-a", "proxy-b"],
                Providers = [],
            },
            catalog);

        Assert.Equal("proxy-a", selectResult.SelectedOutboundName);
        Assert.Equal("proxy-a", fallbackResult.SelectedOutboundName);
        Assert.Equal("proxy-a", urlTestResult.SelectedOutboundName);
        Assert.Contains(RuntimeEventNames.GroupSelected, sink.EventNames);
    }

    [Xunit.Fact]
    public void Selector_Should_Rotate_For_LoadBalance()
    {
        var selector = new DefaultProtocolGroupSelector();
        var catalog = CreateCatalog();
        var group = new ProtocolGroupNode
        {
            Name = "lb-group",
            Type = "load-balance",
            Proxies = ["proxy-a", "proxy-b"],
            Providers = [],
        };

        var first = selector.Select(group, catalog);
        var second = selector.Select(group, catalog);

        Assert.Equal("proxy-a", first.SelectedOutboundName);
        Assert.Equal("proxy-b", second.SelectedOutboundName);
    }

    [Xunit.Fact]
    public void Selector_Should_Respect_Preferred_Outbound_For_Select()
    {
        var store = new InMemoryProtocolGroupStateStore();
        var state = store.GetOrCreate("select-group");
        state.PreferredOutboundName = "proxy-b";

        var selector = new DefaultProtocolGroupSelector(store);
        var result = selector.Select(
            new ProtocolGroupNode
            {
                Name = "select-group",
                Type = "select",
                Proxies = ["proxy-a", "proxy-b"],
                Providers = [],
            },
            CreateCatalog());

        Assert.Equal("proxy-b", result.SelectedOutboundName);
        Assert.Equal(1, state.SelectionCount);
        Assert.Equal("select", state.LastStrategy);
        Assert.Equal(2, state.LastCandidateCount);
        Assert.Equal(2, state.LastHealthyCandidateCount);
        Assert.Equal("proxy-b", state.LastSelectedOutboundName);
        Assert.NotNull(state.LastSelectedAt);
    }

    [Xunit.Fact]
    public void Selector_Should_Skip_Unhealthy_For_Fallback()
    {
        var store = new InMemoryProtocolGroupStateStore();
        var state = store.GetOrCreate("fallback-group");
        state.Members["proxy-a"] = new ProtocolGroupMemberState { IsHealthy = false };
        state.Members["proxy-b"] = new ProtocolGroupMemberState { IsHealthy = true };

        var selector = new DefaultProtocolGroupSelector(store);
        var result = selector.Select(
            new ProtocolGroupNode
            {
                Name = "fallback-group",
                Type = "fallback",
                Proxies = ["proxy-a", "proxy-b"],
                Providers = [],
            },
            CreateCatalog());

        Assert.Equal("proxy-b", result.SelectedOutboundName);
        Assert.Equal(1, state.SelectionCount);
        Assert.Equal("fallback", state.LastStrategy);
        Assert.Equal(2, state.LastCandidateCount);
        Assert.Equal(1, state.LastHealthyCandidateCount);
    }

    [Xunit.Fact]
    public void Selector_Should_Pick_Lowest_Latency_For_UrlTest()
    {
        var store = new InMemoryProtocolGroupStateStore();
        var state = store.GetOrCreate("url-group");
        state.Members["proxy-a"] = new ProtocolGroupMemberState { IsHealthy = true, LastLatencyMs = 120 };
        state.Members["proxy-b"] = new ProtocolGroupMemberState { IsHealthy = true, LastLatencyMs = 30 };

        var selector = new DefaultProtocolGroupSelector(store);
        var result = selector.Select(
            new ProtocolGroupNode
            {
                Name = "url-group",
                Type = "url-test",
                Proxies = ["proxy-a", "proxy-b"],
                Providers = [],
            },
            CreateCatalog());

        Assert.Equal("proxy-b", result.SelectedOutboundName);
        Assert.Equal(1, state.SelectionCount);
        Assert.Equal("url-test", state.LastStrategy);
        Assert.Equal(2, state.LastCandidateCount);
        Assert.Equal(2, state.LastHealthyCandidateCount);
    }

    [Xunit.Fact]
    public void Selector_Should_Record_LoadBalance_Runtime_State()
    {
        var store = new InMemoryProtocolGroupStateStore();
        var selector = new DefaultProtocolGroupSelector(store);
        var catalog = CreateCatalog();
        var group = new ProtocolGroupNode
        {
            Name = "lb-group",
            Type = "load-balance",
            Proxies = ["proxy-a", "proxy-b"],
            Providers = [],
        };

        selector.Select(group, catalog);
        selector.Select(group, catalog);

        var state = store.GetOrCreate("lb-group");
        Assert.Equal(2, state.SelectionCount);
        Assert.Equal("load-balance", state.LastStrategy);
        Assert.Equal(2, state.LastCandidateCount);
        Assert.Equal(2, state.LastHealthyCandidateCount);
        Assert.Equal("proxy-b", state.LastSelectedOutboundName);
        Assert.NotNull(state.LastSelectedAt);
    }

    private static ProtocolRuntimeCatalog CreateCatalog()
    {
        return new ProtocolRuntimeCatalog
        {
            Outbounds = new Dictionary<string, OutboundProtocolNode>(StringComparer.OrdinalIgnoreCase)
            {
                ["proxy-a"] = CreateOutbound("proxy-a"),
                ["proxy-b"] = CreateOutbound("proxy-b"),
            },
            Groups = new Dictionary<string, ProtocolGroupNode>(StringComparer.OrdinalIgnoreCase),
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
    }

    private static RemoteEndpointProtocolNode CreateOutbound(string name)
        => new()
        {
            Name = name,
            Kind = "generic",
            IsBuiltin = false,
            IsProxyGroup = false,
            DialerProxy = null,
            Descriptor = new Mihira.Protocols.Abstractions.ProtocolDescriptor("generic", new Dictionary<string, string>()),
            InstantiationPlan = new ProtocolInstantiationPlan
            {
                CanInstantiateDirectly = true,
                RequiresFactory = true,
                RequiresDialerProxyChain = false,
                IsTerminalBuiltin = false,
                FactoryOptions = new Dictionary<string, string>(),
            },
            Server = null,
            Port = null,
            SupportsUdp = false,
            Family = ProtocolFamily.Generic,
            EndpointPlan = new RemoteEndpointProtocolPlan
            {
                UsesRemoteHostPort = true,
                SupportsTcpConnect = true,
                SupportsUdpAssociate = false,
                RequiresAuthentication = false,
                SupportsTlsLikeHandshake = false,
                TransportKind = ProtocolTransportKind.Tcp,
                AuthenticationKind = ProtocolAuthenticationKind.None,
                SecurityKind = ProtocolSecurityKind.None,
            },
        };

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
