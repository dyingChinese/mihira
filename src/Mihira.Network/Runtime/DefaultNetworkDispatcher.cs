using Mihira.Core.Logging;
using Mihira.Core.Observability;
using Mihira.Network.Abstractions;
using Mihira.Protocols.Abstractions;
using Mihira.Protocols.Models;
using Mihira.Protocols.Runtime;

namespace Mihira.Network.Runtime;

/// <summary>
/// 最小网络调度器闭环：
/// <para>
/// outbound 选择 -> 协议创建 -> 连接 -> 转发。
/// </para>
/// </summary>
public sealed class DefaultNetworkDispatcher : INetworkDispatcher
{
    private readonly ProtocolRuntimeCatalog _protocolCatalog;
    private readonly IProtocolFactory _protocolFactory;
    private readonly IProtocolForwarder _forwarder;
    private readonly IProtocolGroupSelector _groupSelector;
    private readonly IMihiraLogger _logger;
    private readonly IRuntimeEventSink _eventSink;

    public DefaultNetworkDispatcher(
        ProtocolRuntimeCatalog protocolCatalog,
        IProtocolFactory protocolFactory,
        IProtocolForwarder forwarder,
        IMihiraLogger logger,
        IProtocolGroupSelector? groupSelector = null,
        IRuntimeEventSink? eventSink = null)
    {
        _protocolCatalog = protocolCatalog;
        _protocolFactory = protocolFactory;
        _forwarder = forwarder;
        _eventSink = eventSink ?? NullRuntimeEventSink.Instance;
        _groupSelector = groupSelector ?? new DefaultProtocolGroupSelector(eventSink: _eventSink);
        _logger = logger;
    }

    public NetworkDispatchState State { get; } = new();

    public async ValueTask DispatchAsync(DispatchRequest request, CancellationToken cancellationToken)
    {
        var selection = ResolveSelection(request);
        ProtocolGroupSelectionResult? groupSelection = null;
        if (selection.IsGroup)
        {
            groupSelection = ResolveGroupSelection(selection, request.TraceId, request.Attributes);
            selection = ProtocolOutboundSelector.Resolve(_protocolCatalog, groupSelection.SelectedOutboundName);
        }

        var descriptor = selection.Descriptor
            ?? throw new InvalidOperationException("Protocol descriptor is required for concrete outbound");

        State.RecordStarted(
            request.TraceId,
            request.SourceTag,
            request.DestinationHost,
            request.DestinationPort,
            selection.Name,
            descriptor.Type,
            groupSelection?.GroupName);

        _logger.Information("Dispatching outbound", new Dictionary<string, object?>
        {
            [RuntimeEventAttributeKeys.TraceId] = request.TraceId,
            [RuntimeEventAttributeKeys.Outbound] = selection.Name,
            [RuntimeEventAttributeKeys.Protocol] = descriptor.Type,
            [RuntimeEventAttributeKeys.DestinationHost] = request.DestinationHost,
            [RuntimeEventAttributeKeys.DestinationPort] = request.DestinationPort,
            [RuntimeEventAttributeKeys.Group] = groupSelection?.GroupName,
            [RuntimeEventAttributeKeys.GroupStrategy] = groupSelection?.Strategy,
        });
        _eventSink.Publish(new RuntimeEvent
        {
            Name = RuntimeEventNames.DispatchStarted,
            TraceId = request.TraceId,
            Attributes = connectRequestAttributesPreview(request, groupSelection, descriptor.Type),
        });

        var protocol = _protocolFactory.Create(descriptor, _logger);
        var connectRequest = CreateConnectRequest(request, groupSelection);
        var connectContext = ProtocolConnectContextBridge.Create(
            connectRequest,
            streamConnector: CreateStreamConnector(selection, connectRequest.TraceId, connectRequest.Attributes));
        ProtocolConnectResult? connectResult = null;
        try
        {
            connectResult = NormalizeConnectResult(
                await protocol.ConnectAsync(connectContext, cancellationToken),
                connectContext,
                descriptor,
                groupSelection);
            _eventSink.Publish(new RuntimeEvent
            {
                Name = RuntimeEventNames.ProtocolConnectCompleted,
                TraceId = connectResult.TraceId ?? connectContext.TraceId,
                Attributes = connectResult.Attributes,
            });
            if (!connectResult.Connected)
            {
                throw new IOException($"Protocol connection failed: {descriptor.Type}");
            }

            await _forwarder.ForwardAsync(
                new ProtocolForwardContext
                {
                    TraceId = connectResult.TraceId ?? connectContext.TraceId,
                    Attributes = connectResult.Attributes,
                    ConnectContext = connectContext,
                    ConnectResult = connectResult,
                },
                cancellationToken);
            State.RecordCompleted();
        }
        catch (OperationCanceledException)
        {
            State.RecordCancelled();
            _eventSink.Publish(new RuntimeEvent
            {
                Name = RuntimeEventNames.DispatchCancelled,
                TraceId = request.TraceId,
                Attributes = connectRequest.Attributes,
            });
            _logger.Warning("Dispatch cancelled", new Dictionary<string, object?>
            {
                [RuntimeEventAttributeKeys.TraceId] = request.TraceId,
                [RuntimeEventAttributeKeys.Outbound] = selection.Name,
                [RuntimeEventAttributeKeys.Protocol] = descriptor.Type,
            });
            throw;
        }
        catch (Exception ex)
        {
            State.RecordFailed(ex);
            _eventSink.Publish(new RuntimeEvent
            {
                Name = RuntimeEventNames.DispatchFailed,
                TraceId = request.TraceId,
                Attributes = MergeAttributes(
                    connectResult?.Attributes ?? connectRequest.Attributes,
                    new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        [RuntimeEventAttributeKeys.ErrorType] = ex.GetType().Name,
                    }),
            });
            _logger.Error("Dispatch failed", ex, new Dictionary<string, object?>
            {
                [RuntimeEventAttributeKeys.TraceId] = request.TraceId,
                [RuntimeEventAttributeKeys.Outbound] = selection.Name,
                [RuntimeEventAttributeKeys.Protocol] = descriptor.Type,
                [RuntimeEventAttributeKeys.DestinationHost] = request.DestinationHost,
                [RuntimeEventAttributeKeys.DestinationPort] = request.DestinationPort,
            });

            if (connectResult is not null)
            {
                await DisposeServerStreamSafelyAsync(connectResult);
            }

            throw;
        }
    }

    private Func<string, int, CancellationToken, ValueTask<Stream>>? CreateStreamConnector(
        ProtocolSelectionResult selection,
        string? traceId,
        IReadOnlyDictionary<string, string>? attributes)
    {
        if (selection.DialerProxyChain.Count == 0)
        {
            return null;
        }

        var immediateDialerName = selection.DialerProxyChain[0];
        return async (host, port, cancellationToken) =>
        {
            var dialerSelection = ProtocolOutboundSelector.Resolve(_protocolCatalog, immediateDialerName);
            var nextAttributes = attributes;
            if (dialerSelection.IsGroup)
            {
                var dialerGroupSelection = ResolveGroupSelection(dialerSelection, traceId, nextAttributes);
                nextAttributes = MergeAttributes(nextAttributes, dialerGroupSelection.Attributes);
                dialerSelection = ProtocolOutboundSelector.Resolve(_protocolCatalog, dialerGroupSelection.SelectedOutboundName);
            }

            return await ConnectThroughSelectionAsync(dialerSelection, host, port, traceId, nextAttributes, cancellationToken);
        };
    }

    private async ValueTask<Stream> ConnectThroughSelectionAsync(
        ProtocolSelectionResult selection,
        string host,
        int port,
        string? traceId,
        IReadOnlyDictionary<string, string>? attributes,
        CancellationToken cancellationToken)
    {
        var descriptor = selection.Descriptor
            ?? throw new InvalidOperationException("Protocol descriptor is required for chained outbound");

        var protocol = _protocolFactory.Create(descriptor, _logger);
        var connectContext = new ProtocolConnectContext
        {
            TraceId = traceId,
            Attributes = attributes,
            TargetHost = host,
            TargetPort = port,
            ClientStream = Stream.Null,
            ServerStream = null,
            StreamConnector = CreateStreamConnector(selection, traceId, attributes),
        };

        var result = await protocol.ConnectAsync(connectContext, cancellationToken);
        return result.ServerStream;
    }

    private ProtocolSelectionResult ResolveSelection(DispatchRequest request)
    {
        if (request.SelectedProtocol is not null)
        {
            return new ProtocolSelectionResult
            {
                Name = request.SelectedOutboundName ?? request.SelectedProtocol.Type,
                IsBuiltin = false,
                IsGroup = false,
                Descriptor = request.SelectedProtocol,
                Outbound = null,
                Group = null,
                DialerProxyChain = [],
            };
        }

        if (string.IsNullOrWhiteSpace(request.SelectedOutboundName))
        {
            throw new InvalidOperationException("DispatchRequest requires SelectedProtocol or SelectedOutboundName");
        }

        return ProtocolOutboundSelector.Resolve(_protocolCatalog, request.SelectedOutboundName);
    }

    private ProtocolGroupSelectionResult ResolveGroupSelection(
        ProtocolSelectionResult selection,
        string? traceId,
        IReadOnlyDictionary<string, string>? attributes)
    {
        if (selection.Group is null)
        {
            throw new InvalidOperationException($"Protocol group metadata missing: {selection.Name}");
        }

        return _groupSelector.Select(selection.Group, _protocolCatalog, traceId, attributes);
    }

    private static IReadOnlyDictionary<string, string> connectRequestAttributesPreview(
        DispatchRequest request,
        ProtocolGroupSelectionResult? groupSelection,
        string protocolType)
        => MergeAttributes(
            MergeAttributes(request.Attributes, groupSelection?.Attributes),
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [RuntimeEventAttributeKeys.Protocol] = protocolType,
            });

    private static async ValueTask DisposeServerStreamSafelyAsync(ProtocolConnectResult result)
    {
        if (!result.DisposeServerStreamOnCompletion)
        {
            return;
        }

        try
        {
            if (result.ServerStream is IAsyncDisposable asyncDisposable)
            {
                await asyncDisposable.DisposeAsync();
            }
            else
            {
                result.ServerStream.Dispose();
            }
        }
        catch
        {
            // 忽略清理阶段异常，保留原始失败原因。
        }
    }

    private DispatchRequest CreateConnectRequest(DispatchRequest request, ProtocolGroupSelectionResult? groupSelection)
    {
        return new DispatchRequest
        {
            TraceId = request.TraceId,
            Attributes = MergeAttributes(request.Attributes, groupSelection?.Attributes),
            SourceTag = request.SourceTag,
            DestinationHost = request.DestinationHost,
            DestinationPort = request.DestinationPort,
            ClientStream = request.ClientStream,
            SelectedOutboundName = request.SelectedOutboundName,
            SelectedProtocol = request.SelectedProtocol,
        };
    }

    private static ProtocolConnectResult NormalizeConnectResult(
        ProtocolConnectResult result,
        ProtocolConnectContext context,
        ProtocolDescriptor descriptor,
        ProtocolGroupSelectionResult? groupSelection)
    {
        return new ProtocolConnectResult
        {
            TraceId = result.TraceId ?? context.TraceId,
            Connected = result.Connected,
            SupportsUdpRelay = result.SupportsUdpRelay,
            ServerStream = result.ServerStream,
            DisposeServerStreamOnCompletion = result.DisposeServerStreamOnCompletion,
            DisposeClientStreamOnCompletion = result.DisposeClientStreamOnCompletion,
            Attributes = MergeAttributes(
                MergeAttributes(context.Attributes, groupSelection?.Attributes),
                MergeAttributes(
                    result.Attributes,
                    new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["protocol"] = descriptor.Type,
                    })),
        };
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
