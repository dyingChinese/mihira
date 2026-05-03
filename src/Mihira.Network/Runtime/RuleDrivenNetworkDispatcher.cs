using Mihira.Network.Abstractions;
using Mihira.Rules.Abstractions;
using Mihira.Core.Observability;
using System.Net;

namespace Mihira.Network.Runtime;

/// <summary>
/// 带规则执行入口的网络调度器。
/// <para>
/// 先执行规则，得到 outbound，再委托给 `DefaultNetworkDispatcher`。
/// </para>
/// </summary>
public sealed class RuleDrivenNetworkDispatcher : INetworkDispatcher
{
    private readonly IRuleEngine _ruleEngine;
    private readonly DefaultNetworkDispatcher _innerDispatcher;
    private readonly IRuntimeEventSink _eventSink;

    public RuleDrivenNetworkDispatcher(IRuleEngine ruleEngine, DefaultNetworkDispatcher innerDispatcher, IRuntimeEventSink? eventSink = null)
    {
        _ruleEngine = ruleEngine;
        _innerDispatcher = innerDispatcher;
        _eventSink = eventSink ?? NullRuntimeEventSink.Instance;
    }

    public NetworkDispatchState State { get; } = new();

    public async ValueTask DispatchAsync(DispatchRequest request, CancellationToken cancellationToken)
    {
        var traceId = request.TraceId ?? Guid.NewGuid().ToString("n");
        try
        {
            var decision = await _ruleEngine.EvaluateAsync(
                new RuleInput
                {
                    TraceId = traceId,
                    Attributes = request.Attributes,
                    SourceIp = null,
                    SourceCountryCode = null,
                    SourceAsn = null,
                    SourcePort = null,
                    DestinationHost = request.DestinationHost,
                    DestinationIp = IPAddress.TryParse(request.DestinationHost, out var ip) ? ip.ToString() : null,
                    DestinationCountryCode = null,
                    DestinationAsn = null,
                    DestinationGeoSiteTags = null,
                    DestinationPort = request.DestinationPort,
                    Network = "tcp",
                    SourceTag = request.SourceTag,
                    InboundName = request.SourceTag,
                    InboundType = null,
                    InboundUser = null,
                    InboundPort = null,
                    UserId = null,
                    Dscp = null,
                    ProcessName = null,
                    ProcessPath = null,
                },
                cancellationToken);

            var effectiveTraceId = decision.TraceId ?? traceId;
            State.RecordStarted(
                effectiveTraceId,
                request.SourceTag,
                request.DestinationHost,
                request.DestinationPort,
                decision.SelectedOutboundName,
                decision.OutboundProtocol?.Type,
                null);

            _eventSink.Publish(new RuntimeEvent
            {
                Name = RuntimeEventNames.RuleDecisionApplied,
                TraceId = effectiveTraceId,
                Attributes = decision.Attributes,
            });

            await _innerDispatcher.DispatchAsync(
                new DispatchRequest
                {
                    TraceId = effectiveTraceId,
                    Attributes = MergeAttributes(request.Attributes, decision.Attributes),
                    SourceTag = request.SourceTag,
                    DestinationHost = request.DestinationHost,
                    DestinationPort = request.DestinationPort,
                    ClientStream = request.ClientStream,
                    SelectedOutboundName = decision.SelectedOutboundName,
                    SelectedProtocol = decision.OutboundProtocol,
                },
                cancellationToken);

            State.RecordCompleted();
        }
        catch (OperationCanceledException)
        {
            State.RecordCancelled();
            throw;
        }
        catch (Exception ex)
        {
            State.RecordFailed(ex);
            throw;
        }
    }

    private static IReadOnlyDictionary<string, string> MergeAttributes(
        IReadOnlyDictionary<string, string>? left,
        IReadOnlyDictionary<string, string>? right)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (left is not null)
        {
            foreach (var (key, value) in left)
            {
                result[key] = value;
            }
        }

        if (right is not null)
        {
            foreach (var (key, value) in right)
            {
                result[key] = value;
            }
        }

        return result;
    }
}
