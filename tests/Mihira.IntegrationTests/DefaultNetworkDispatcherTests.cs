using Mihira.Core.Logging;
using Mihira.Network.Abstractions;
using Mihira.Network.Runtime;
using Mihira.Protocols.Abstractions;
using Mihira.Protocols.Models;
using Mihira.Protocols.Runtime;

namespace Mihira.IntegrationTests;

public sealed class DefaultNetworkDispatcherTests
{
    [Xunit.Fact]
    public async Task Dispatcher_Should_Use_SelectedProtocol_When_Provided()
    {
        var protocol = new TestProtocol();
        var factory = new TestFactory(protocol);
        var forwarder = new TestForwarder();
        var dispatcher = new DefaultNetworkDispatcher(CreateCatalog(), factory, forwarder, new TestLogger());

        using var client = new MemoryStream();
        await dispatcher.DispatchAsync(
            new DispatchRequest
            {
                SourceTag = "mixed-main",
                DestinationHost = "example.com",
                DestinationPort = 443,
                ClientStream = client,
                SelectedProtocol = new ProtocolDescriptor("direct", new Dictionary<string, string>()),
            },
            CancellationToken.None);

        Assert.True(protocol.Called);
        Assert.True(forwarder.Called);
    }

    [Xunit.Fact]
    public async Task Dispatcher_Should_Resolve_Group_And_Forward()
    {
        var protocol = new TestProtocol();
        var factory = new TestFactory(protocol);
        var forwarder = new TestForwarder();
        var dispatcher = new DefaultNetworkDispatcher(CreateCatalog(), factory, forwarder, new TestLogger());

        using var client = new MemoryStream();
        await dispatcher.DispatchAsync(
            new DispatchRequest
            {
                SourceTag = "mixed-main",
                DestinationHost = "example.com",
                DestinationPort = 443,
                ClientStream = client,
                SelectedOutboundName = "group-a",
            },
            CancellationToken.None);

        Assert.True(protocol.Called);
        Assert.True(forwarder.Called);
    }

    [Xunit.Fact]
    public async Task Dispatcher_Should_Resolve_Dialer_Proxy_Chain()
    {
        var chainProtocol = new ChainTopProtocol();
        var dialerProtocol = new DialerProtocol();
        var factory = new ChainFactory(chainProtocol, dialerProtocol);
        var forwarder = new TestForwarder();
        var dispatcher = new DefaultNetworkDispatcher(CreateCatalogWithDialerChain(), factory, forwarder, new TestLogger());

        using var client = new MemoryStream();
        await dispatcher.DispatchAsync(
            new DispatchRequest
            {
                SourceTag = "mixed-main",
                DestinationHost = "example.com",
                DestinationPort = 443,
                ClientStream = client,
                SelectedOutboundName = "chain-top",
            },
            CancellationToken.None);

        Assert.True(chainProtocol.Called);
        Assert.True(chainProtocol.UsedConnector);
        Assert.True(dialerProtocol.Called);
        Assert.Equal("proxy.chain.local", dialerProtocol.Host);
        Assert.Equal(9000, dialerProtocol.Port);
        Assert.True(forwarder.Called);
    }

    [Xunit.Fact]
    public async Task Dispatcher_Should_Log_And_Dispose_Server_Stream_On_Forwarder_Failure()
    {
        var protocol = new TestProtocol(new TrackingStream());
        var factory = new TestFactory(protocol);
        var logger = new RecordingLogger();
        var dispatcher = new DefaultNetworkDispatcher(CreateCatalog(), factory, new ThrowingForwarder(), logger);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            using var client = new MemoryStream();
            await dispatcher.DispatchAsync(
                new DispatchRequest
                {
                    SourceTag = "mixed-main",
                    DestinationHost = "example.com",
                    DestinationPort = 443,
                    ClientStream = client,
                    SelectedProtocol = new ProtocolDescriptor("direct", new Dictionary<string, string>()),
                },
                CancellationToken.None);
        });

        Assert.True(protocol.Stream.Disposed);
        Assert.True(logger.ErrorCalled);
    }

    [Xunit.Fact]
    public async Task Dispatcher_Should_Rotate_LoadBalance_Group()
    {
        var protocolA = new NamedProtocol("a");
        var protocolB = new NamedProtocol("b");
        var factory = new NamedFactory(protocolA, protocolB);
        var forwarder = new TestForwarder();
        var dispatcher = new DefaultNetworkDispatcher(CreateCatalogWithLoadBalanceGroup(), factory, forwarder, new TestLogger());

        using var client1 = new MemoryStream();
        await dispatcher.DispatchAsync(
            new DispatchRequest
            {
                SourceTag = "mixed-main",
                DestinationHost = "example.com",
                DestinationPort = 443,
                ClientStream = client1,
                SelectedOutboundName = "lb-group",
            },
            CancellationToken.None);

        using var client2 = new MemoryStream();
        await dispatcher.DispatchAsync(
            new DispatchRequest
            {
                SourceTag = "mixed-main",
                DestinationHost = "example.com",
                DestinationPort = 443,
                ClientStream = client2,
                SelectedOutboundName = "lb-group",
            },
            CancellationToken.None);

        Assert.Equal(1, protocolA.Calls);
        Assert.Equal(1, protocolB.Calls);
    }

    [Xunit.Fact]
    public async Task Dispatcher_Should_Use_Injected_Group_Selector()
    {
        var protocol = new TestProtocol();
        var factory = new TestFactory(protocol);
        var forwarder = new TestForwarder();
        var selector = new FixedGroupSelector("proxy-a");
        var dispatcher = new DefaultNetworkDispatcher(CreateCatalog(), factory, forwarder, new TestLogger(), selector);

        using var client = new MemoryStream();
        await dispatcher.DispatchAsync(
            new DispatchRequest
            {
                SourceTag = "mixed-main",
                DestinationHost = "example.com",
                DestinationPort = 443,
                ClientStream = client,
                SelectedOutboundName = "group-a",
            },
            CancellationToken.None);

        Assert.True(selector.Called);
        Assert.True(protocol.Called);
    }

    [Xunit.Fact]
    public async Task Dispatcher_Should_Merge_Trace_And_Attributes_Across_Request_Group_And_Protocol()
    {
        var protocol = new TestProtocolWithAttributes();
        var factory = new TestFactory(protocol);
        var forwarder = new CapturingForwarder();
        var selector = new FixedGroupSelector("proxy-a");
        var dispatcher = new DefaultNetworkDispatcher(CreateCatalog(), factory, forwarder, new TestLogger(), selector);

        using var client = new MemoryStream();
        await dispatcher.DispatchAsync(
            new DispatchRequest
            {
                TraceId = "trace-merge",
                Attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["requestStage"] = "entry",
                },
                SourceTag = "mixed-main",
                DestinationHost = "example.com",
                DestinationPort = 443,
                ClientStream = client,
                SelectedOutboundName = "group-a",
            },
            CancellationToken.None);

        Assert.Equal("trace-merge", protocol.ObservedTraceId);
        Assert.Equal("entry", protocol.ObservedAttributes!["requestStage"]);
        Assert.Equal("fixed", protocol.ObservedAttributes!["groupStrategy"]);
        Assert.Equal("trace-merge", forwarder.TraceId);
        Assert.Equal("entry", forwarder.Attributes!["requestStage"]);
        Assert.Equal("fixed", forwarder.Attributes!["groupStrategy"]);
        Assert.Equal("protocol-connected", forwarder.Attributes!["protocolStage"]);
    }

    [Xunit.Fact]
    public async Task Dispatcher_Should_Record_Runtime_State_On_Success()
    {
        var protocol = new TestProtocol();
        var factory = new TestFactory(protocol);
        var forwarder = new TestForwarder();
        var dispatcher = new DefaultNetworkDispatcher(CreateCatalog(), factory, forwarder, new TestLogger());

        using var client = new MemoryStream();
        await dispatcher.DispatchAsync(
            new DispatchRequest
            {
                TraceId = "trace-dispatch-ok",
                SourceTag = "mixed-main",
                DestinationHost = "example.com",
                DestinationPort = 443,
                ClientStream = client,
                SelectedOutboundName = "group-a",
            },
            CancellationToken.None);

        Assert.Equal(1, dispatcher.State.DispatchCount);
        Assert.Equal(1, dispatcher.State.CompletedCount);
        Assert.Equal(0, dispatcher.State.FailedCount);
        Assert.Equal("trace-dispatch-ok", dispatcher.State.LastTraceId);
        Assert.Equal("mixed-main", dispatcher.State.LastSourceTag);
        Assert.Equal("example.com", dispatcher.State.LastDestinationHost);
        Assert.Equal(443, dispatcher.State.LastDestinationPort);
        Assert.Equal("proxy-a", dispatcher.State.LastSelectedOutboundName);
        Assert.Equal("socks5", dispatcher.State.LastProtocolType);
        Assert.Equal("group-a", dispatcher.State.LastGroupName);
    }

    [Xunit.Fact]
    public async Task Dispatcher_Should_Record_Runtime_State_On_Failure()
    {
        var protocol = new TestProtocol(new TrackingStream());
        var factory = new TestFactory(protocol);
        var dispatcher = new DefaultNetworkDispatcher(CreateCatalog(), factory, new ThrowingForwarder(), new TestLogger());

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            using var client = new MemoryStream();
            await dispatcher.DispatchAsync(
                new DispatchRequest
                {
                    TraceId = "trace-dispatch-fail",
                    SourceTag = "mixed-main",
                    DestinationHost = "example.com",
                    DestinationPort = 443,
                    ClientStream = client,
                    SelectedProtocol = new ProtocolDescriptor("direct", new Dictionary<string, string>()),
                },
                CancellationToken.None);
        });

        Assert.Equal(1, dispatcher.State.DispatchCount);
        Assert.Equal(0, dispatcher.State.CompletedCount);
        Assert.Equal(1, dispatcher.State.FailedCount);
        Assert.Equal("trace-dispatch-fail", dispatcher.State.LastTraceId);
        Assert.Equal("direct", dispatcher.State.LastProtocolType);
        Assert.Equal("InvalidOperationException", dispatcher.State.LastErrorType);
    }

    [Xunit.Fact]
    public async Task Dispatcher_Should_Respect_Group_Runtime_State()
    {
        var protocolA = new NamedProtocol("a");
        var protocolB = new NamedProtocol("b");
        var factory = new NamedFactory(protocolA, protocolB);
        var forwarder = new TestForwarder();
        var store = new InMemoryProtocolGroupStateStore();
        store.GetOrCreate("lb-group").Members["proxy-a"] = new ProtocolGroupMemberState { IsHealthy = false };
        store.GetOrCreate("lb-group").Members["proxy-b"] = new ProtocolGroupMemberState { IsHealthy = true, LastLatencyMs = 20 };
        var selector = new DefaultProtocolGroupSelector(store);
        var dispatcher = new DefaultNetworkDispatcher(CreateCatalogWithLoadBalanceGroup(), factory, forwarder, new TestLogger(), selector);

        using var client = new MemoryStream();
        await dispatcher.DispatchAsync(
            new DispatchRequest
            {
                SourceTag = "mixed-main",
                DestinationHost = "example.com",
                DestinationPort = 443,
                ClientStream = client,
                SelectedOutboundName = "lb-group",
            },
            CancellationToken.None);

        Assert.Equal(0, protocolA.Calls);
        Assert.Equal(1, protocolB.Calls);
    }

    private static ProtocolRuntimeCatalog CreateCatalog()
    {
        return new ProtocolRuntimeCatalog
        {
            Outbounds = new Dictionary<string, OutboundProtocolNode>(StringComparer.OrdinalIgnoreCase)
            {
                ["proxy-a"] = new RemoteEndpointProtocolNode
                {
                    Name = "proxy-a",
                    Kind = "socks5",
                    IsBuiltin = false,
                    IsProxyGroup = false,
                    DialerProxy = null,
                    Descriptor = new ProtocolDescriptor("socks5", new Dictionary<string, string>
                    {
                        ["server"] = "127.0.0.1",
                        ["port"] = "1080",
                    }),
                    InstantiationPlan = new ProtocolInstantiationPlan
                    {
                        CanInstantiateDirectly = true,
                        RequiresFactory = true,
                        RequiresDialerProxyChain = false,
                        IsTerminalBuiltin = false,
                        FactoryOptions = new Dictionary<string, string>(),
                    },
                    Server = "127.0.0.1",
                    Port = 1080,
                    SupportsUdp = false,
                    Family = ProtocolFamily.Socks,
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
                },
            },
            Groups = new Dictionary<string, ProtocolGroupNode>(StringComparer.OrdinalIgnoreCase)
            {
                ["group-a"] = new ProtocolGroupNode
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
    }

    private static ProtocolRuntimeCatalog CreateCatalogWithDialerChain()
    {
        return new ProtocolRuntimeCatalog
        {
            Outbounds = new Dictionary<string, OutboundProtocolNode>(StringComparer.OrdinalIgnoreCase)
            {
                ["chain-top"] = new RemoteEndpointProtocolNode
                {
                    Name = "chain-top",
                    Kind = "chain-top",
                    IsBuiltin = false,
                    IsProxyGroup = false,
                    DialerProxy = "dialer-a",
                    Descriptor = new ProtocolDescriptor("chain-top", new Dictionary<string, string>()),
                    InstantiationPlan = new ProtocolInstantiationPlan
                    {
                        CanInstantiateDirectly = true,
                        RequiresFactory = true,
                        RequiresDialerProxyChain = true,
                        IsTerminalBuiltin = false,
                        FactoryOptions = new Dictionary<string, string>(),
                    },
                    Server = "proxy.chain.local",
                    Port = 9000,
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
                },
                ["dialer-a"] = new RemoteEndpointProtocolNode
                {
                    Name = "dialer-a",
                    Kind = "dialer",
                    IsBuiltin = false,
                    IsProxyGroup = false,
                    DialerProxy = null,
                    Descriptor = new ProtocolDescriptor("dialer", new Dictionary<string, string>()),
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
    }

    private static ProtocolRuntimeCatalog CreateCatalogWithLoadBalanceGroup()
    {
        return new ProtocolRuntimeCatalog
        {
            Outbounds = new Dictionary<string, OutboundProtocolNode>(StringComparer.OrdinalIgnoreCase)
            {
                ["proxy-a"] = CreateRemoteOutbound("proxy-a", "proto-a"),
                ["proxy-b"] = CreateRemoteOutbound("proxy-b", "proto-b"),
            },
            Groups = new Dictionary<string, ProtocolGroupNode>(StringComparer.OrdinalIgnoreCase)
            {
                ["lb-group"] = new ProtocolGroupNode
                {
                    Name = "lb-group",
                    Type = "load-balance",
                    Proxies = ["proxy-a", "proxy-b"],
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
    }

    private static RemoteEndpointProtocolNode CreateRemoteOutbound(string name, string protocolType)
        => new()
        {
            Name = name,
            Kind = protocolType,
            IsBuiltin = false,
            IsProxyGroup = false,
            DialerProxy = null,
            Descriptor = new ProtocolDescriptor(protocolType, new Dictionary<string, string>()),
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

    private sealed class TestFactory : IProtocolFactory
    {
        private readonly IProxyProtocol _protocol;

        public TestFactory(IProxyProtocol protocol)
        {
            _protocol = protocol;
        }

        public IProxyProtocol Create(ProtocolDescriptor descriptor, IMihiraLogger logger) => _protocol;
    }

    private sealed class ChainFactory : IProtocolFactory
    {
        private readonly IProxyProtocol _top;
        private readonly IProxyProtocol _dialer;

        public ChainFactory(IProxyProtocol top, IProxyProtocol dialer)
        {
            _top = top;
            _dialer = dialer;
        }

        public IProxyProtocol Create(ProtocolDescriptor descriptor, IMihiraLogger logger)
            => descriptor.Type switch
            {
                "chain-top" => _top,
                "dialer" => _dialer,
                _ => throw new InvalidOperationException(descriptor.Type),
            };
    }

    private sealed class NamedFactory : IProtocolFactory
    {
        private readonly IProxyProtocol _a;
        private readonly IProxyProtocol _b;

        public NamedFactory(IProxyProtocol a, IProxyProtocol b)
        {
            _a = a;
            _b = b;
        }

        public IProxyProtocol Create(ProtocolDescriptor descriptor, IMihiraLogger logger)
            => descriptor.Type switch
            {
                "proto-a" => _a,
                "proto-b" => _b,
                _ => throw new InvalidOperationException(descriptor.Type),
            };
    }

    private sealed class TestProtocol : IProxyProtocol
    {
        public TestProtocol(Stream? stream = null)
        {
            Stream = stream ?? new MemoryStream();
        }

        public bool Called { get; private set; }
        public Stream Stream { get; }

        public string Name => "test";

        public ValueTask<ProtocolConnectResult> ConnectAsync(ProtocolConnectContext context, CancellationToken cancellationToken)
        {
            Called = true;
            return ValueTask.FromResult(new ProtocolConnectResult
            {
                Connected = true,
                SupportsUdpRelay = false,
                ServerStream = Stream,
            });
        }
    }

    private sealed class TestProtocolWithAttributes : IProxyProtocol
    {
        public string Name => "test-with-attrs";
        public string? ObservedTraceId { get; private set; }
        public IReadOnlyDictionary<string, string>? ObservedAttributes { get; private set; }

        public ValueTask<ProtocolConnectResult> ConnectAsync(ProtocolConnectContext context, CancellationToken cancellationToken)
        {
            ObservedTraceId = context.TraceId;
            ObservedAttributes = context.Attributes;
            return ValueTask.FromResult(new ProtocolConnectResult
            {
                TraceId = context.TraceId,
                Connected = true,
                SupportsUdpRelay = false,
                ServerStream = new MemoryStream(),
                Attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["protocolStage"] = "protocol-connected",
                },
            });
        }
    }

    private sealed class ChainTopProtocol : IProxyProtocol
    {
        public bool Called { get; private set; }
        public bool UsedConnector { get; private set; }

        public string Name => "chain-top";

        public async ValueTask<ProtocolConnectResult> ConnectAsync(ProtocolConnectContext context, CancellationToken cancellationToken)
        {
            Called = true;
            UsedConnector = context.StreamConnector is not null;
            var nested = await context.ConnectToAsync("proxy.chain.local", 9000, cancellationToken);
            return new ProtocolConnectResult
            {
                Connected = true,
                SupportsUdpRelay = false,
                ServerStream = nested,
            };
        }
    }

    private sealed class NamedProtocol : IProxyProtocol
    {
        public NamedProtocol(string name)
        {
            Name = name;
        }

        public int Calls { get; private set; }
        public string Name { get; }

        public ValueTask<ProtocolConnectResult> ConnectAsync(ProtocolConnectContext context, CancellationToken cancellationToken)
        {
            Calls++;
            return ValueTask.FromResult(new ProtocolConnectResult
            {
                Connected = true,
                SupportsUdpRelay = false,
                ServerStream = new MemoryStream(),
            });
        }
    }

    private sealed class DialerProtocol : IProxyProtocol
    {
        public bool Called { get; private set; }
        public string? Host { get; private set; }
        public int Port { get; private set; }

        public string Name => "dialer";

        public ValueTask<ProtocolConnectResult> ConnectAsync(ProtocolConnectContext context, CancellationToken cancellationToken)
        {
            Called = true;
            Host = context.TargetHost;
            Port = context.TargetPort;
            return ValueTask.FromResult(new ProtocolConnectResult
            {
                Connected = true,
                SupportsUdpRelay = false,
                ServerStream = new MemoryStream(),
            });
        }
    }

    private sealed class TestForwarder : IProtocolForwarder
    {
        public bool Called { get; private set; }

        public ValueTask ForwardAsync(ProtocolForwardContext context, CancellationToken cancellationToken)
        {
            Called = context.ConnectResult.Connected;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class CapturingForwarder : IProtocolForwarder
    {
        public string? TraceId { get; private set; }
        public IReadOnlyDictionary<string, string>? Attributes { get; private set; }

        public ValueTask ForwardAsync(ProtocolForwardContext context, CancellationToken cancellationToken)
        {
            TraceId = context.TraceId;
            Attributes = context.Attributes;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class ThrowingForwarder : IProtocolForwarder
    {
        public ValueTask ForwardAsync(ProtocolForwardContext context, CancellationToken cancellationToken)
            => ValueTask.FromException(new InvalidOperationException("forward failed"));
    }

    private sealed class TestLogger : IMihiraLogger
    {
        public void Trace(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Debug(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Information(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Warning(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Error(string message, Exception? exception = null, IReadOnlyDictionary<string, object?>? fields = null) { }
    }

    private sealed class RecordingLogger : IMihiraLogger
    {
        public bool ErrorCalled { get; private set; }

        public void Trace(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Debug(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Information(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Warning(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Error(string message, Exception? exception = null, IReadOnlyDictionary<string, object?>? fields = null)
        {
            ErrorCalled = true;
        }
    }

    private sealed class FixedGroupSelector : IProtocolGroupSelector
    {
        private readonly string _selected;

        public FixedGroupSelector(string selected)
        {
            _selected = selected;
        }

        public bool Called { get; private set; }

        public ProtocolGroupSelectionResult Select(
            ProtocolGroupNode group,
            ProtocolRuntimeCatalog catalog,
            string? traceId = null,
            IReadOnlyDictionary<string, string>? attributes = null)
        {
            Called = true;
            return new ProtocolGroupSelectionResult
            {
                TraceId = traceId,
                GroupName = group.Name,
                Strategy = "fixed",
                SelectedOutboundName = _selected,
                CandidateOutbounds = group.Proxies,
                Attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["groupStrategy"] = "fixed",
                },
            };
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
}
