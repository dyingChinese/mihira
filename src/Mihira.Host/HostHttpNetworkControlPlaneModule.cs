using System.Net;
using Mihira.Core.Logging;
using Mihira.Core.Modularity;

namespace Mihira.Host;

internal interface IHostHttpAcceptedExchange : IAsyncDisposable
{
    HostRawHttpExchange Exchange { get; }
    ValueTask FlushAsync(CancellationToken cancellationToken);
}

internal interface IHostHttpExchangeAcceptor : IAsyncDisposable
{
    string Name { get; }
    ValueTask StartAsync(CancellationToken cancellationToken);
    ValueTask StopAsync(CancellationToken cancellationToken);
    ValueTask<IHostHttpAcceptedExchange?> AcceptAsync(CancellationToken cancellationToken);
}

internal sealed class HostHttpListenerHostHttpExchangeAcceptor : IHostHttpExchangeAcceptor
{
    private readonly HttpListener _listener = new();
    private readonly string _prefix;
    private bool _started;

    public HostHttpListenerHostHttpExchangeAcceptor(HostControlPlaneBindingOptions binding)
    {
        _prefix = BuildPrefix(binding);
        Name = $"http-listener:{_prefix}";
    }

    public string Name { get; }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_started)
        {
            return ValueTask.CompletedTask;
        }

        _listener.Prefixes.Add(_prefix);
        _listener.Start();
        _started = true;
        return ValueTask.CompletedTask;
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_started)
        {
            return ValueTask.CompletedTask;
        }

        _started = false;
        _listener.Stop();
        return ValueTask.CompletedTask;
    }

    public async ValueTask<IHostHttpAcceptedExchange?> AcceptAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_started)
        {
            return null;
        }

        try
        {
            var context = await _listener.GetContextAsync().WaitAsync(cancellationToken);
            return new HttpListenerAcceptedExchange(context);
        }
        catch (HttpListenerException)
        {
            return null;
        }
        catch (ObjectDisposedException)
        {
            return null;
        }
    }

    public ValueTask DisposeAsync()
    {
        if (_started)
        {
            _listener.Stop();
            _started = false;
        }

        _listener.Close();
        return ValueTask.CompletedTask;
    }

    public override string ToString() => Name;

    internal static string BuildPrefix(HostControlPlaneBindingOptions binding)
    {
        var address = binding.BindAddress;
        if (string.IsNullOrWhiteSpace(address) || string.Equals(address, "0.0.0.0", StringComparison.OrdinalIgnoreCase))
        {
            address = "+";
        }

        var port = binding.Port ?? 9090;
        return $"http://{address}:{port}/";
    }
}

internal sealed class HttpListenerAcceptedExchange : IHostHttpAcceptedExchange
{
    private readonly HttpListenerContext _context;

    public HttpListenerAcceptedExchange(HttpListenerContext context)
    {
        _context = context;
        Exchange = new HostRawHttpExchange
        {
            Request = new HostRawHttpRequest
            {
                Method = context.Request.HttpMethod,
                Path = context.Request.Url?.AbsolutePath ?? "/",
                Accept = context.Request.Headers["Accept"],
            },
        };
    }

    public HostRawHttpExchange Exchange { get; }

    public async ValueTask FlushAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var response = Exchange.Response ?? new HostRawHttpResponse
        {
            StatusCode = 500,
            ContentType = "text/plain; charset=utf-8",
            Body = "Internal Server Error: no response written",
        };

        _context.Response.StatusCode = response.StatusCode;
        _context.Response.ContentType = response.ContentType;
        using var writer = new StreamWriter(_context.Response.OutputStream);
        await writer.WriteAsync(response.Body.AsMemory(), cancellationToken);
        await writer.FlushAsync(cancellationToken);
        _context.Response.Close();
    }

    public ValueTask DisposeAsync()
    {
        _context.Response.Close();
        return ValueTask.CompletedTask;
    }
}

internal sealed class HostHttpNetworkControlPlaneModule : IModule
{
    private readonly object _gate = new();
    private readonly SemaphoreSlim _lifecycleGate = new(1, 1);
    private readonly HostHttpControlPlaneListener _listener;
    private IHostHttpExchangeAcceptor _acceptor;
    private readonly Func<IHostHttpExchangeAcceptor>? _acceptorFactory;
    private readonly HostControlPlaneBindingCoordinator? _bindingCoordinator;
    private readonly IMihiraLogger _logger;
    private CancellationTokenSource? _loopCts;
    private Task? _loopTask;
    private HostHttpRuntimePhase _phase;
    private string? _lastError;
    private bool _isDraining;
    private bool _started;
    private long _restartCount;
    private DateTimeOffset? _lastRestartAttemptedAt;
    private DateTimeOffset? _lastRestartCompletedAt;
    private bool? _lastRestartSucceeded;
    private string? _lastRestartMessage;
    private DateTimeOffset? _lastBindingMutationAttemptedAt;
    private DateTimeOffset? _lastBindingMutationCompletedAt;
    private bool? _lastBindingMutationSucceeded;
    private bool _lastBindingMutationRolledBack;
    private string? _lastBindingMutationMessage;

    public HostHttpNetworkControlPlaneModule(
        HostHttpControlPlaneListener listener,
        IHostHttpExchangeAcceptor acceptor,
        Func<IHostHttpExchangeAcceptor>? acceptorFactory,
        HostControlPlaneBindingCoordinator? bindingCoordinator,
        IMihiraLogger logger)
    {
        _listener = listener;
        _acceptor = acceptor;
        _acceptorFactory = acceptorFactory;
        _bindingCoordinator = bindingCoordinator;
        _logger = logger;
        _phase = HostHttpRuntimePhase.Created;
    }

    public HostHttpNetworkControlPlaneModule(
        HostHttpControlPlaneListener listener,
        IHostHttpExchangeAcceptor acceptor,
        IMihiraLogger logger)
        : this(listener, acceptor, acceptorFactory: null, bindingCoordinator: null, logger)
    {
    }

    public string Name => "http-control-plane-runtime";
    public string Version => "0.1.0-skeleton";
    public HostHttpRuntimeStatusSnapshot CurrentStatus => CreateStatusSnapshot();

    public ValueTask InitializeAsync(CancellationToken cancellationToken)
        => ValueTask.CompletedTask;

    public async ValueTask StartAsync(CancellationToken cancellationToken)
    {
        await _lifecycleGate.WaitAsync(cancellationToken);
        try
        {
            if (_started)
            {
                return;
            }

            await StartCoreAsync(cancellationToken);
            _started = true;
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    public async ValueTask StopAsync(CancellationToken cancellationToken)
    {
        await _lifecycleGate.WaitAsync(cancellationToken);
        try
        {
            if (!_started)
            {
                return;
            }

            await StopCoreAsync(cancellationToken, disposeAcceptor: false);
            _started = false;
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    public async ValueTask<HostManagementHttpRuntimeRestartResult> RestartAsync(CancellationToken cancellationToken = default)
    {
        await _lifecycleGate.WaitAsync(cancellationToken);
        try
        {
            var previousPhase = CurrentStatus.Phase.ToString();
            return await RestartAsyncCore(previousPhase, cancellationToken);
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    public async ValueTask<HostManagementHttpRuntimeBindingMutationResult> UpdateBindingAsync(
        string? bindAddress,
        int? port,
        CancellationToken cancellationToken = default)
    {
        await _lifecycleGate.WaitAsync(cancellationToken);
        try
        {
            if (_bindingCoordinator is null || _acceptorFactory is null)
            {
                return new HostManagementHttpRuntimeBindingMutationResult
                {
                    Accepted = false,
                    Message = "HTTP runtime binding mutation is not available.",
                    PreviousBindAddress = _bindingCoordinator?.Current.BindAddress,
                    PreviousPort = _bindingCoordinator?.Current.Port,
                    CurrentBindAddress = _bindingCoordinator?.Current.BindAddress,
                    CurrentPort = _bindingCoordinator?.Current.Port,
                    RuntimePhase = CurrentStatus.Phase.ToString(),
                    RolledBack = false,
                };
            }

            var previous = _bindingCoordinator.Current;
            var candidate = new HostControlPlaneBindingOptions
            {
                Enabled = previous.Enabled,
                ListenerKind = previous.ListenerKind,
                BindAddress = bindAddress ?? previous.BindAddress,
                Port = port ?? previous.Port,
                Source = "management-update",
            };

            MarkBindingMutationAttempt("HTTP runtime binding update requested.");
            var validation = HostControlPlaneBindingValidator.Validate(candidate);
            if (!validation.IsValid)
            {
                CompleteBindingMutationAttempt(
                    success: false,
                    rolledBack: false,
                    message: validation.Reason ?? "Invalid HTTP runtime binding.");
                return new HostManagementHttpRuntimeBindingMutationResult
                {
                    Accepted = false,
                    Message = validation.Reason ?? "Invalid HTTP runtime binding.",
                    PreviousBindAddress = previous.BindAddress,
                    PreviousPort = previous.Port,
                    CurrentBindAddress = previous.BindAddress,
                    CurrentPort = previous.Port,
                    RuntimePhase = CurrentStatus.Phase.ToString(),
                    RolledBack = false,
                };
            }

            _bindingCoordinator.Update(candidate);
            var previousPhase = CurrentStatus.Phase.ToString();
            var restart = await RestartAsyncCore(previousPhase, cancellationToken);
            if (!restart.Accepted)
            {
                _bindingCoordinator.Update(previous);
                CompleteBindingMutationAttempt(
                    success: false,
                    rolledBack: true,
                    message: $"HTTP runtime binding update failed: {restart.Message}");
            }
            else
            {
                CompleteBindingMutationAttempt(
                    success: true,
                    rolledBack: false,
                    message: "HTTP runtime binding updated and restart triggered.");
            }

            return new HostManagementHttpRuntimeBindingMutationResult
            {
                Accepted = restart.Accepted,
                Message = restart.Accepted
                    ? "HTTP runtime binding updated and restart triggered."
                    : $"HTTP runtime binding update failed: {restart.Message}",
                PreviousBindAddress = previous.BindAddress,
                PreviousPort = previous.Port,
                CurrentBindAddress = candidate.BindAddress,
                CurrentPort = candidate.Port,
                RuntimePhase = CurrentStatus.Phase.ToString(),
                RolledBack = !restart.Accepted,
            };
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _lifecycleGate.WaitAsync(CancellationToken.None);
        try
        {
            if (_started)
            {
                await StopCoreAsync(CancellationToken.None, disposeAcceptor: true);
                _started = false;
            }
            else
            {
                await _acceptor.DisposeAsync();
                UpdateStatus(HostHttpRuntimePhase.Stopped, null, isDraining: false);
            }
        }
        finally
        {
            _lifecycleGate.Release();
            _lifecycleGate.Dispose();
        }
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            IHostHttpAcceptedExchange? accepted;
            try
            {
                accepted = await _acceptor.AcceptAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                UpdateStatus(HostHttpRuntimePhase.Faulted, $"accept-failed: {ex.Message}", isDraining: false);
                _logger.Error("HTTP control-plane accept failed.", ex, ToLogFields(CurrentStatus));
                await Task.Delay(100, cancellationToken);
                continue;
            }

            if (accepted is null)
            {
                await Task.Delay(10, cancellationToken);
                continue;
            }

            await using var exchange = accepted;
            try
            {
                await HostHttpTransportBridge.ProcessAsync(exchange.Exchange, _listener, cancellationToken);
                await exchange.FlushAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                UpdateStatus(HostHttpRuntimePhase.Faulted, $"exchange-failed: {ex.Message}", isDraining: false);
                _logger.Error("HTTP control-plane exchange handling failed.", ex, ToLogFields(CurrentStatus));
            }
        }
    }

    private async ValueTask<HostManagementHttpRuntimeRestartResult> RestartAsyncCore(
        string previousPhase,
        CancellationToken cancellationToken)
    {
        if (_acceptorFactory is null)
        {
            return new HostManagementHttpRuntimeRestartResult
            {
                Accepted = false,
                Message = "HTTP runtime restart is not available.",
                PreviousPhase = previousPhase,
                CurrentPhase = previousPhase,
            };
        }

        try
        {
            MarkRestartAttempt("HTTP runtime restart requested.");
            UpdateStatus(HostHttpRuntimePhase.Restarting, null, isDraining: true);
            if (_started)
            {
                await StopCoreAsync(cancellationToken, disposeAcceptor: true);
            }
            else
            {
                await _acceptor.DisposeAsync();
                UpdateStatus(HostHttpRuntimePhase.Stopped, null, isDraining: false);
            }

            _acceptor = _acceptorFactory();
            await StartCoreAsync(cancellationToken);
            _started = true;
            CompleteRestartAttempt(success: true, "HTTP runtime restarted.");
            return new HostManagementHttpRuntimeRestartResult
            {
                Accepted = true,
                Message = "HTTP runtime restarted.",
                PreviousPhase = previousPhase,
                CurrentPhase = CurrentStatus.Phase.ToString(),
            };
        }
        catch (Exception ex)
        {
            UpdateStatus(HostHttpRuntimePhase.Faulted, $"restart-failed: {ex.Message}", isDraining: false);
            _started = false;
            CompleteRestartAttempt(success: false, $"HTTP runtime restart failed: {ex.Message}");
            _logger.Error("HTTP control-plane runtime restart failed.", ex, ToLogFields(CurrentStatus));
            return new HostManagementHttpRuntimeRestartResult
            {
                Accepted = false,
                Message = $"HTTP runtime restart failed: {ex.Message}",
                PreviousPhase = previousPhase,
                CurrentPhase = CurrentStatus.Phase.ToString(),
            };
        }
    }

    private void MarkBindingMutationAttempt(string message)
    {
        lock (_gate)
        {
            _lastBindingMutationAttemptedAt = DateTimeOffset.UtcNow;
            _lastBindingMutationSucceeded = null;
            _lastBindingMutationRolledBack = false;
            _lastBindingMutationMessage = message;
        }
    }

    private void CompleteBindingMutationAttempt(bool success, bool rolledBack, string message)
    {
        lock (_gate)
        {
            _lastBindingMutationCompletedAt = DateTimeOffset.UtcNow;
            _lastBindingMutationSucceeded = success;
            _lastBindingMutationRolledBack = rolledBack;
            _lastBindingMutationMessage = message;
        }
    }

    private void MarkRestartAttempt(string message)
    {
        lock (_gate)
        {
            _restartCount++;
            _lastRestartAttemptedAt = DateTimeOffset.UtcNow;
            _lastRestartSucceeded = null;
            _lastRestartMessage = message;
        }
    }

    private void CompleteRestartAttempt(bool success, string message)
    {
        lock (_gate)
        {
            _lastRestartCompletedAt = DateTimeOffset.UtcNow;
            _lastRestartSucceeded = success;
            _lastRestartMessage = message;
        }
    }

    private async ValueTask StartCoreAsync(CancellationToken cancellationToken)
    {
        UpdateStatus(HostHttpRuntimePhase.Starting, null, isDraining: false);
        try
        {
            await _acceptor.StartAsync(cancellationToken);
            _loopCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _loopTask = RunLoopAsync(_loopCts.Token);
            UpdateStatus(HostHttpRuntimePhase.Running, null, isDraining: false);
            _logger.Information("HTTP control-plane runtime started.", new Dictionary<string, object?>(ToLogFields(CurrentStatus), StringComparer.OrdinalIgnoreCase)
            {
                ["acceptor"] = _acceptor.Name,
                ["listener"] = _listener.Name,
            });
        }
        catch (Exception ex)
        {
            UpdateStatus(HostHttpRuntimePhase.Faulted, $"start-failed: {ex.Message}", isDraining: false);
            _logger.Error("HTTP control-plane runtime start failed.", ex, ToLogFields(CurrentStatus));
            throw;
        }
    }

    private async ValueTask StopCoreAsync(CancellationToken cancellationToken, bool disposeAcceptor)
    {
        UpdateStatus(HostHttpRuntimePhase.Stopping, null, isDraining: true);
        if (_loopCts is not null)
        {
            _loopCts.Cancel();
        }

        await _acceptor.StopAsync(cancellationToken);
        if (_loopTask is not null)
        {
            try
            {
                await _loopTask;
            }
            catch (OperationCanceledException)
            {
            }
        }

        _loopCts?.Dispose();
        _loopCts = null;
        _loopTask = null;

        if (disposeAcceptor)
        {
            await _acceptor.DisposeAsync();
        }

        UpdateStatus(HostHttpRuntimePhase.Stopped, null, isDraining: false);
        _logger.Information("HTTP control-plane runtime stopped.", ToLogFields(CurrentStatus));
    }

    private void UpdateStatus(HostHttpRuntimePhase phase, string? lastError, bool isDraining)
    {
        lock (_gate)
        {
            _phase = phase;
            _lastError = lastError;
            _isDraining = isDraining;
        }
    }

    private HostHttpRuntimeStatusSnapshot CreateStatusSnapshot()
    {
        lock (_gate)
        {
            return new HostHttpRuntimeStatusSnapshot
            {
                Phase = _phase,
                AcceptorName = _acceptor.Name,
                ListenerName = _listener.Name,
                LastError = _lastError,
                IsDraining = _isDraining,
                RestartCount = _restartCount,
                LastRestartAttemptedAt = _lastRestartAttemptedAt,
                LastRestartCompletedAt = _lastRestartCompletedAt,
                LastRestartSucceeded = _lastRestartSucceeded,
                LastRestartMessage = _lastRestartMessage,
                LastBindingMutationAttemptedAt = _lastBindingMutationAttemptedAt,
                LastBindingMutationCompletedAt = _lastBindingMutationCompletedAt,
                LastBindingMutationSucceeded = _lastBindingMutationSucceeded,
                LastBindingMutationRolledBack = _lastBindingMutationRolledBack,
                LastBindingMutationMessage = _lastBindingMutationMessage,
            };
        }
    }

    private static IReadOnlyDictionary<string, object?> ToLogFields(HostHttpRuntimeStatusSnapshot status)
    {
        return new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["httpRuntimePhase"] = status.Phase.ToString(),
            ["httpRuntimeAcceptor"] = status.AcceptorName,
            ["httpRuntimeListener"] = status.ListenerName,
            ["httpRuntimeLastError"] = status.LastError,
            ["httpRuntimeIsDraining"] = status.IsDraining,
            ["httpRuntimeRestartCount"] = status.RestartCount,
            ["httpRuntimeLastRestartAttemptedAt"] = status.LastRestartAttemptedAt,
            ["httpRuntimeLastRestartCompletedAt"] = status.LastRestartCompletedAt,
            ["httpRuntimeLastRestartSucceeded"] = status.LastRestartSucceeded,
            ["httpRuntimeLastRestartMessage"] = status.LastRestartMessage,
            ["httpRuntimeLastBindingMutationAttemptedAt"] = status.LastBindingMutationAttemptedAt,
            ["httpRuntimeLastBindingMutationCompletedAt"] = status.LastBindingMutationCompletedAt,
            ["httpRuntimeLastBindingMutationSucceeded"] = status.LastBindingMutationSucceeded,
            ["httpRuntimeLastBindingMutationRolledBack"] = status.LastBindingMutationRolledBack,
            ["httpRuntimeLastBindingMutationMessage"] = status.LastBindingMutationMessage,
        };
    }
}

internal static class HostHttpNetworkControlPlaneModuleFactory
{
    public static IModule? Create(
        HostControlPlaneBindingCoordinator bindingCoordinator,
        IReadOnlyList<IHostControlPlaneListener> listeners,
        IMihiraLogger logger,
        Func<IHostHttpExchangeAcceptor, IHostHttpExchangeAcceptor>? acceptorDecorator = null)
    {
        var binding = bindingCoordinator.Current;
        if (binding.ListenerKind != HostControlPlaneListenerKind.HttpRuntime)
        {
            return null;
        }

        var listener = listeners.OfType<HostHttpControlPlaneListener>().FirstOrDefault();
        if (listener is null)
        {
            return null;
        }

        IHostHttpExchangeAcceptor acceptor = new HostHttpListenerHostHttpExchangeAcceptor(binding);
        if (acceptorDecorator is not null)
        {
            acceptor = acceptorDecorator(acceptor);
        }

        return new HostHttpNetworkControlPlaneModule(
            listener,
            acceptor,
            () =>
            {
                IHostHttpExchangeAcceptor recreated = new HostHttpListenerHostHttpExchangeAcceptor(bindingCoordinator.Current);
                if (acceptorDecorator is not null)
                {
                    recreated = acceptorDecorator(recreated);
                }

                return recreated;
            },
            bindingCoordinator,
            logger);
    }
}

internal enum HostHttpRuntimePhase
{
    Created,
    Starting,
    Restarting,
    Running,
    Stopping,
    Stopped,
    Faulted,
}

internal sealed class HostHttpRuntimeStatusSnapshot
{
    public required HostHttpRuntimePhase Phase { get; init; }
    public required string AcceptorName { get; init; }
    public required string ListenerName { get; init; }
    public string? LastError { get; init; }
    public required bool IsDraining { get; init; }
    public required long RestartCount { get; init; }
    public DateTimeOffset? LastRestartAttemptedAt { get; init; }
    public DateTimeOffset? LastRestartCompletedAt { get; init; }
    public bool? LastRestartSucceeded { get; init; }
    public string? LastRestartMessage { get; init; }
    public DateTimeOffset? LastBindingMutationAttemptedAt { get; init; }
    public DateTimeOffset? LastBindingMutationCompletedAt { get; init; }
    public bool? LastBindingMutationSucceeded { get; init; }
    public required bool LastBindingMutationRolledBack { get; init; }
    public string? LastBindingMutationMessage { get; init; }
}
