using Mihira.Core.Logging;
using Mihira.Core.Observability;
using Mihira.Network.Abstractions;
using Mihira.Network.Runtime;
using Mihira.Protocols.Abstractions;
using Mihira.Protocols.Models;
using Mihira.Protocols.Runtime;
using Mihira.Rules.Abstractions;

namespace Mihira.IntegrationTests;

public sealed class RuleDrivenNetworkDispatcherTests
{
    [Xunit.Fact]
    public async Task RuleDrivenDispatcher_Should_Resolve_Outbound_From_Rules_And_Dispatch()
    {
        var ruleEngine = new StubRuleEngine();
        var protocol = new StubProtocol();
        var forwarder = new StubForwarder();

        var inner = new DefaultNetworkDispatcher(
            CreateProtocolCatalog(),
            new StubFactory(protocol),
            forwarder,
            new StubLogger());

        var dispatcher = new RuleDrivenNetworkDispatcher(ruleEngine, inner);

        using var client = new MemoryStream();
        await dispatcher.DispatchAsync(
            new DispatchRequest
            {
                SourceTag = "mixed-main",
                DestinationHost = "example.com",
                DestinationPort = 443,
                ClientStream = client,
            },
            CancellationToken.None);

        Assert.True(ruleEngine.Called);
        Assert.True(protocol.Called);
        Assert.True(forwarder.Called);
    }

    [Xunit.Fact]
    public async Task RuleDrivenDispatcher_Should_Propagate_Trace_And_Attributes()
    {
        var eventSink = new RecordingEventSink();
        var ruleEngine = new StubRuleEngine
        {
            ReturnedTraceId = "trace-123",
            ReturnedAttributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["ruleStage"] = "matched",
            },
            EventSink = eventSink,
        };
        var protocol = new StubProtocol();
        var forwarder = new StubForwarder();

        var inner = new DefaultNetworkDispatcher(
            CreateProtocolCatalog(),
            new StubFactory(protocol),
            forwarder,
            new StubLogger(),
            eventSink: eventSink);

        var dispatcher = new RuleDrivenNetworkDispatcher(ruleEngine, inner, eventSink);

        using var client = new MemoryStream();
        await dispatcher.DispatchAsync(
            new DispatchRequest
            {
                TraceId = "trace-123",
                Attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["entry"] = "request",
                },
                SourceTag = "mixed-main",
                DestinationHost = "example.com",
                DestinationPort = 443,
                ClientStream = client,
            },
            CancellationToken.None);

        Assert.Equal("trace-123", ruleEngine.ObservedTraceId);
        Assert.Equal("trace-123", protocol.ObservedTraceId);
        Assert.Equal("request", protocol.ObservedAttributes!["entry"]);
        Assert.Equal("matched", protocol.ObservedAttributes!["ruleStage"]);
        Assert.Equal("trace-123", forwarder.ObservedTraceId);
        Assert.Equal("matched", forwarder.ObservedAttributes!["ruleStage"]);
        Assert.Equal("stub", forwarder.ObservedAttributes!["protocolStage"]);
        Assert.Contains(RuntimeEventNames.RuleMatched, eventSink.EventNames);
        Assert.Contains(RuntimeEventNames.RuleDecisionApplied, eventSink.EventNames);
        Assert.Contains(RuntimeEventNames.DispatchStarted, eventSink.EventNames);
        Assert.Contains(RuntimeEventNames.ProtocolConnectCompleted, eventSink.EventNames);
    }

    [Xunit.Fact]
    public async Task RuleDrivenDispatcher_Should_Record_Runtime_State()
    {
        var ruleEngine = new StubRuleEngine
        {
            ReturnedTraceId = "trace-network-1",
        };
        var protocol = new StubProtocol();
        var forwarder = new StubForwarder();

        var inner = new DefaultNetworkDispatcher(
            CreateProtocolCatalog(),
            new StubFactory(protocol),
            forwarder,
            new StubLogger());

        var dispatcher = new RuleDrivenNetworkDispatcher(ruleEngine, inner);

        using var client = new MemoryStream();
        await dispatcher.DispatchAsync(
            new DispatchRequest
            {
                SourceTag = "mixed-main",
                DestinationHost = "example.com",
                DestinationPort = 443,
                ClientStream = client,
            },
            CancellationToken.None);

        Assert.Equal(1, dispatcher.State.DispatchCount);
        Assert.Equal(1, dispatcher.State.CompletedCount);
        Assert.Equal(0, dispatcher.State.FailedCount);
        Assert.Equal("trace-network-1", dispatcher.State.LastTraceId);
        Assert.Equal("mixed-main", dispatcher.State.LastSourceTag);
        Assert.Equal("example.com", dispatcher.State.LastDestinationHost);
        Assert.Equal(443, dispatcher.State.LastDestinationPort);
        Assert.Equal("Proxy-A", dispatcher.State.LastSelectedOutboundName);
    }

    [Xunit.Fact]
    public async Task RuleDrivenDispatcher_Should_Record_Runtime_State_On_Rule_Failure()
    {
        var ruleEngine = new ThrowingRuleEngine();
        var protocol = new StubProtocol();
        var forwarder = new StubForwarder();
        var inner = new DefaultNetworkDispatcher(
            CreateProtocolCatalog(),
            new StubFactory(protocol),
            forwarder,
            new StubLogger());
        var dispatcher = new RuleDrivenNetworkDispatcher(ruleEngine, inner);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            using var client = new MemoryStream();
            await dispatcher.DispatchAsync(
                new DispatchRequest
                {
                    TraceId = "trace-network-fail",
                    SourceTag = "mixed-main",
                    DestinationHost = "example.com",
                    DestinationPort = 443,
                    ClientStream = client,
                },
                CancellationToken.None);
        });

        Assert.Equal(0, dispatcher.State.CompletedCount);
        Assert.Equal(1, dispatcher.State.FailedCount);
        Assert.Equal("InvalidOperationException", dispatcher.State.LastErrorType);
    }

    private static ProtocolRuntimeCatalog CreateProtocolCatalog()
    {
        return new ProtocolRuntimeCatalog
        {
            Outbounds = new Dictionary<string, OutboundProtocolNode>(StringComparer.OrdinalIgnoreCase)
            {
                ["Proxy-A"] = new BuiltinProtocolNode
                {
                    Name = "Proxy-A",
                    Kind = "direct",
                    IsBuiltin = true,
                    IsProxyGroup = false,
                    DialerProxy = null,
                    Descriptor = new ProtocolDescriptor("direct", new Dictionary<string, string>()),
                    InstantiationPlan = new ProtocolInstantiationPlan
                    {
                        CanInstantiateDirectly = false,
                        RequiresFactory = false,
                        RequiresDialerProxyChain = false,
                        IsTerminalBuiltin = true,
                        FactoryOptions = new Dictionary<string, string>(),
                    },
                    Behavior = BuiltinProtocolBehavior.Direct,
                },
            },
            Groups = new Dictionary<string, ProtocolGroupNode>(StringComparer.OrdinalIgnoreCase),
            SelectionPlan = new ProtocolSelectionPlan
            {
                SupportsBuiltinOutbounds = true,
                SupportsProxyGroups = false,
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

    private sealed class StubRuleEngine : IRuleEngine
    {
        public bool Called { get; private set; }
        public string? ObservedTraceId { get; private set; }
        public string? ReturnedTraceId { get; init; }
        public IReadOnlyDictionary<string, string>? ReturnedAttributes { get; init; }
        public IRuntimeEventSink? EventSink { get; init; }

        public ValueTask<RuleDecision> EvaluateAsync(RuleInput input, CancellationToken cancellationToken)
        {
            Called = true;
            ObservedTraceId = input.TraceId;
            var decision = new RuleDecision("Proxy-A", "Proxy-A", null, ReturnedAttributes, ReturnedTraceId);
            EventSink?.Publish(new RuntimeEvent
            {
                Name = RuntimeEventNames.RuleMatched,
                TraceId = decision.TraceId,
                Attributes = decision.Attributes,
            });
            return ValueTask.FromResult(decision);
        }
    }

    private sealed class StubFactory : IProtocolFactory
    {
        private readonly IProxyProtocol _protocol;

        public StubFactory(IProxyProtocol protocol)
        {
            _protocol = protocol;
        }

        public IProxyProtocol Create(ProtocolDescriptor descriptor, IMihiraLogger logger) => _protocol;
    }

    private sealed class ThrowingRuleEngine : IRuleEngine
    {
        public ValueTask<RuleDecision> EvaluateAsync(RuleInput input, CancellationToken cancellationToken)
            => ValueTask.FromException<RuleDecision>(new InvalidOperationException("rule-failed"));
    }

    private sealed class StubProtocol : IProxyProtocol
    {
        public bool Called { get; private set; }
        public string? ObservedTraceId { get; private set; }
        public IReadOnlyDictionary<string, string>? ObservedAttributes { get; private set; }

        public string Name => "stub";

        public ValueTask<ProtocolConnectResult> ConnectAsync(ProtocolConnectContext context, CancellationToken cancellationToken)
        {
            Called = true;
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
                    ["protocolStage"] = "stub",
                },
            });
        }
    }

    private sealed class StubForwarder : IProtocolForwarder
    {
        public bool Called { get; private set; }
        public string? ObservedTraceId { get; private set; }
        public IReadOnlyDictionary<string, string>? ObservedAttributes { get; private set; }

        public ValueTask ForwardAsync(ProtocolForwardContext context, CancellationToken cancellationToken)
        {
            Called = true;
            ObservedTraceId = context.TraceId;
            ObservedAttributes = context.Attributes;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class StubLogger : IMihiraLogger
    {
        public void Trace(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Debug(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Information(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Warning(string message, IReadOnlyDictionary<string, object?>? fields = null) { }
        public void Error(string message, Exception? exception = null, IReadOnlyDictionary<string, object?>? fields = null) { }
    }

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
