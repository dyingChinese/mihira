using Mihira.Core.Logging;
using Mihira.Core.Modularity;

namespace Mihira.Host;

internal sealed class HostControlPlaneContextProvider
{
    private readonly Func<HostRuntimeDiagnosticsSnapshot> _diagnosticsSnapshotFactory;
    private readonly Func<IReadOnlyList<IModule>> _modulesFactory;
    private readonly Func<HostManagementReloadResult>? _reloadAction;
    private readonly HostControlPlaneBindingOptions? _controlPlaneBinding;
    private readonly Func<HostControlPlaneBindingOptions?>? _controlPlaneBindingAccessor;
    private readonly Func<HostManagementHttpRuntimeRestartResult>? _httpRuntimeRestartAction;
    private readonly Func<string?, int?, HostManagementHttpRuntimeBindingMutationResult>? _httpRuntimeBindingMutationAction;

    public HostControlPlaneContextProvider(
        Func<HostRuntimeDiagnosticsSnapshot> diagnosticsSnapshotFactory,
        Func<IReadOnlyList<IModule>> modulesFactory,
        Func<HostManagementReloadResult>? reloadAction = null,
        HostControlPlaneBindingOptions? controlPlaneBinding = null,
        Func<HostManagementHttpRuntimeRestartResult>? httpRuntimeRestartAction = null,
        Func<string?, int?, HostManagementHttpRuntimeBindingMutationResult>? httpRuntimeBindingMutationAction = null,
        Func<HostControlPlaneBindingOptions?>? controlPlaneBindingAccessor = null)
    {
        _diagnosticsSnapshotFactory = diagnosticsSnapshotFactory;
        _modulesFactory = modulesFactory;
        _reloadAction = reloadAction;
        _controlPlaneBinding = controlPlaneBinding;
        _controlPlaneBindingAccessor = controlPlaneBindingAccessor;
        _httpRuntimeRestartAction = httpRuntimeRestartAction;
        _httpRuntimeBindingMutationAction = httpRuntimeBindingMutationAction;
    }

    public HostControlPlaneContext GetCurrentContext()
        => HostControlPlaneContextBuilder.Build(
            _diagnosticsSnapshotFactory(),
            _modulesFactory(),
            _reloadAction,
            _controlPlaneBindingAccessor?.Invoke() ?? _controlPlaneBinding,
            _httpRuntimeRestartAction,
            _httpRuntimeBindingMutationAction);
}

internal sealed class HostEmbeddedControlPlaneServer : IModule
{
    private readonly object _gate = new();
    private readonly HostControlPlaneContextProvider _contextProvider;
    private readonly IMihiraLogger _logger;
    private readonly IReadOnlyList<IHostControlPlaneListener> _listeners;
    private bool _initialized;
    private bool _started;

    public HostEmbeddedControlPlaneServer(
        HostControlPlaneContextProvider contextProvider,
        IReadOnlyList<IHostControlPlaneListener>? listeners,
        IMihiraLogger logger)
    {
        _contextProvider = contextProvider;
        _listeners = listeners ?? [];
        _logger = logger;
    }

    public HostEmbeddedControlPlaneServer(
        HostControlPlaneContextProvider contextProvider,
        IMihiraLogger logger)
        : this(contextProvider, listeners: null, logger)
    {
    }

    public string Name => "embedded-control-plane";
    public string Version => "0.1.0-skeleton";

    public ValueTask InitializeAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            _initialized = true;
        }

        _logger.Information("Embedded control-plane initialized.");
        return ValueTask.CompletedTask;
    }

    public async ValueTask StartAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (!_initialized)
            {
                throw new InvalidOperationException("Embedded control-plane must be initialized before start.");
            }

            _started = true;
        }

        _logger.Information("Embedded control-plane started.");
        foreach (var listener in _listeners)
        {
            await listener.StartAsync(DispatchAsync, cancellationToken);
        }
    }

    public async ValueTask StopAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            _started = false;
        }

        _logger.Information("Embedded control-plane stopped.");
        foreach (var listener in _listeners)
        {
            await listener.StopAsync(cancellationToken);
        }
    }

    public async ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            _initialized = false;
            _started = false;
        }

        foreach (var listener in _listeners)
        {
            await listener.DisposeAsync();
        }
    }

    public ValueTask<HostControlPlaneTransportResponse> HandleAsync(
        HostControlPlaneTransportRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            if (!_started)
            {
                return ValueTask.FromResult(new HostControlPlaneTransportResponse
                {
                    StatusCode = 503,
                    ContentType = "text/plain; charset=utf-8",
                    Body = "Control plane is not running",
                });
            }
        }

        return DispatchAsync(request, cancellationToken);
    }

    private ValueTask<HostControlPlaneTransportResponse> DispatchAsync(
        HostControlPlaneTransportRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var context = _contextProvider.GetCurrentContext();
        var response = HostControlPlaneTransportAdapter.Handle(context, request);
        _logger.Information("Embedded control-plane handled request.", new Dictionary<string, object?>
        {
            ["path"] = request.Path,
            ["statusCode"] = response.StatusCode,
            ["contentType"] = response.ContentType,
        });
        return ValueTask.FromResult(response);
    }
}
