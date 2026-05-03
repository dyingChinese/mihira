using Mihira.Core.Logging;
using Mihira.Core.Modularity;

namespace Mihira.Host;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        // 说明：此处仅提供“骨架”。后续应实现：
        // - 模块装配（可插件化）
        // - 监听端口/入站处理（TCP/UDP/HTTP/SOCKS 等）
        // - 规则引擎 + 网络调度 + 协议栈
        // - 更完整的配置热重载切换与运行中资源替换

        IMihiraLogger logger = new ConsoleMihiraLogger();
        var diagnosticsMode = ParseDiagnosticsPrintMode(args);
        HostRuntimeReloadCoordinator? reloadCoordinator = null;
        var runtime = CreateRuntime(args, logger, ref reloadCoordinator, out var loadedConfig, logMessages: diagnosticsMode == HostDiagnosticsPrintMode.None);
        var stateCoordinator = reloadCoordinator is null
            ? new HostRuntimeStateCoordinator(runtime, logger)
            : new HostRuntimeStateCoordinator(reloadCoordinator.CurrentActivation, logger);
        if (reloadCoordinator is not null)
        {
            reloadCoordinator.StateCoordinator = stateCoordinator;
        }
        var summary = HostRuntimeDiagnostics.CreateSummary(runtime);
        var controlPlaneBinding = HostControlPlaneBindingResolver.Resolve(args, loadedConfig);
        var controlPlaneBindingValidation = HostControlPlaneBindingValidator.Validate(controlPlaneBinding);
        var controlPlaneBindingCoordinator = new HostControlPlaneBindingCoordinator(controlPlaneBinding);

        var modules = new List<IModule>();
        var controlPlaneListeners = HostControlPlaneListenerFactory.CreateListeners(controlPlaneBindingCoordinator.Current);
        HostHttpNetworkControlPlaneModule? httpControlPlaneRuntimeModule = null;
        var controlPlaneProvider = new HostControlPlaneContextProvider(
            () => CreateCurrentDiagnosticsSnapshot(reloadCoordinator, runtime, summary, loadedConfig, stateCoordinator, httpControlPlaneRuntimeModule),
            () => modules,
            CreateReloadAction(reloadCoordinator),
            controlPlaneBindingCoordinator.Current,
            controlPlaneBinding.ListenerKind == HostControlPlaneListenerKind.HttpRuntime
                ? CreateHttpRuntimeRestartAction(() => httpControlPlaneRuntimeModule)
                : null,
            controlPlaneBinding.ListenerKind == HostControlPlaneListenerKind.HttpRuntime
                ? CreateHttpRuntimeBindingMutationAction(controlPlaneBindingCoordinator, () => httpControlPlaneRuntimeModule)
                : null,
            () => controlPlaneBindingCoordinator.Current);
        modules.Add(new HostEmbeddedControlPlaneServer(controlPlaneProvider, controlPlaneListeners, logger));
        var httpControlPlaneRuntime = HostHttpNetworkControlPlaneModuleFactory.Create(controlPlaneBindingCoordinator, controlPlaneListeners, logger);
        if (httpControlPlaneRuntime is not null)
        {
            httpControlPlaneRuntimeModule = httpControlPlaneRuntime as HostHttpNetworkControlPlaneModule;
            modules.Add(httpControlPlaneRuntime);
        }

        var startupSnapshot = CreateCurrentDiagnosticsSnapshot(reloadCoordinator, runtime, summary, loadedConfig, stateCoordinator, httpControlPlaneRuntimeModule);
        var startupFields = new Dictionary<string, object?>(HostRuntimeDiagnostics.ToLogFields(startupSnapshot), StringComparer.OrdinalIgnoreCase)
        {
            ["args"] = string.Join(" ", args),
            ["controlPlaneEnabled"] = controlPlaneBinding.Enabled,
            ["controlPlaneListenerKind"] = controlPlaneBinding.ListenerKind.ToString(),
            ["controlPlaneBindAddress"] = controlPlaneBinding.BindAddress,
            ["controlPlanePort"] = controlPlaneBinding.Port,
            ["controlPlaneBindingSource"] = controlPlaneBinding.Source,
            ["controlPlaneBindingValid"] = controlPlaneBindingValidation.IsValid,
            ["controlPlaneBindingReason"] = controlPlaneBindingValidation.Reason,
        };

        if (diagnosticsMode != HostDiagnosticsPrintMode.None)
        {
            Console.WriteLine(RenderDiagnosticsSnapshot(startupSnapshot, diagnosticsMode));
            reloadCoordinator?.Dispose();
            return 0;
        }

        logger.Information("Mihira Host starting...", startupFields);
        if (!controlPlaneBindingValidation.IsValid)
        {
            logger.Error($"Invalid control-plane binding: {controlPlaneBindingValidation.Reason}", null);
            reloadCoordinator?.Dispose();
            return 1;
        }

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        try
        {
            stateCoordinator.TransitionTo(HostRuntimePhase.Initializing, runtime, "host-startup");
            reloadCoordinator?.StartWatching();
            foreach (var m in modules)
            {
                await m.InitializeAsync(cts.Token);
            }

            stateCoordinator.TransitionTo(HostRuntimePhase.Starting, runtime, "module-start");
            foreach (var m in modules)
            {
                await m.StartAsync(cts.Token);
            }

            stateCoordinator.TransitionTo(HostRuntimePhase.Running, CreateCurrentActivation(reloadCoordinator, runtime, summary, loadedConfig), "host-running");
            var runningSnapshot = CreateCurrentDiagnosticsSnapshot(reloadCoordinator, runtime, summary, loadedConfig, stateCoordinator, httpControlPlaneRuntimeModule);
            logger.Information("Mihira Host started. Press Ctrl+C to stop.",
                HostRuntimeDiagnostics.ToLogFields(runningSnapshot));
            await Task.Delay(Timeout.Infinite, cts.Token);
        }
        catch (OperationCanceledException)
        {
            stateCoordinator.TransitionTo(HostRuntimePhase.Stopping, CreateCurrentActivation(reloadCoordinator, runtime, summary, loadedConfig), "cancellation");
            logger.Information("Cancellation requested, stopping...");
        }
        catch (Exception ex)
        {
            stateCoordinator.TransitionTo(HostRuntimePhase.Faulted, CreateCurrentActivation(reloadCoordinator, runtime, summary, loadedConfig), "unhandled-exception");
            logger.Error("Unhandled exception in host.", ex);
            return 1;
        }
        finally
        {
            reloadCoordinator?.Dispose();
            foreach (var m in modules.AsEnumerable().Reverse())
            {
                try
                {
                    await m.StopAsync(CancellationToken.None);
                    await m.DisposeAsync();
                }
                catch (Exception ex)
                {
                    logger.Error($"Module stop failed: {m.Name}", ex);
                }
            }

            stateCoordinator.TransitionTo(HostRuntimePhase.Stopped, CreateCurrentActivation(reloadCoordinator, runtime, summary, loadedConfig), "host-stopped");
        }

        var stoppedSnapshot = CreateCurrentDiagnosticsSnapshot(reloadCoordinator, runtime, summary, loadedConfig, stateCoordinator, httpControlPlaneRuntimeModule);
        logger.Information("Mihira Host stopped.",
            HostRuntimeDiagnostics.ToLogFields(stoppedSnapshot));
        return 0;
    }

    private static HostRuntimeComposition CreateRuntime(
        string[] args,
        IMihiraLogger logger,
        ref HostRuntimeReloadCoordinator? reloadCoordinator,
        out HostLoadedConfig? loadedConfig,
        bool logMessages)
    {
        loadedConfig = TryLoadConfig(args, logger, logMessages);
        if (loadedConfig is null)
        {
            return HostRuntimeBootstrap.CreateDefault(logger);
        }

        reloadCoordinator = new HostRuntimeReloadCoordinator(loadedConfig, logger);
        return reloadCoordinator.CurrentComposition;
    }

    private static HostLoadedConfig? TryLoadConfig(string[] args, IMihiraLogger logger, bool logMessages)
    {
        var configPath = ParseConfigPath(args);
        if (string.IsNullOrWhiteSpace(configPath))
        {
            if (logMessages)
            {
                logger.Information("No config path supplied, using default runtime composition.");
            }
            return null;
        }

        var loaded = HostConfigLoader.LoadFromPath(configPath);
        if (logMessages)
        {
            logger.Information("Config loaded for host startup.", new Dictionary<string, object?>
            {
                ["configPath"] = loaded.Path,
                ["configFormat"] = loaded.Snapshot.Format,
                ["configLoadedAt"] = loaded.Snapshot.LoadedAt,
            });
        }
        return loaded;
    }

    private static string? ParseConfigPath(IReadOnlyList<string> args)
    {
        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            if (string.Equals(arg, "--config", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "-c", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Count)
                {
                    return args[i + 1];
                }

                return null;
            }
        }

        return null;
    }

    private static HostDiagnosticsPrintMode ParseDiagnosticsPrintMode(IReadOnlyList<string> args)
    {
        foreach (var arg in args)
        {
            if (string.Equals(arg, "--print-diagnostics-json", StringComparison.OrdinalIgnoreCase))
            {
                return HostDiagnosticsPrintMode.Json;
            }

            if (string.Equals(arg, "--print-diagnostics-text", StringComparison.OrdinalIgnoreCase)
                || string.Equals(arg, "--print-diagnostics", StringComparison.OrdinalIgnoreCase))
            {
                return HostDiagnosticsPrintMode.Text;
            }
        }

        return HostDiagnosticsPrintMode.None;
    }

    private static string RenderDiagnosticsSnapshot(
        HostRuntimeDiagnosticsSnapshot snapshot,
        HostDiagnosticsPrintMode mode)
    {
        var request = mode switch
        {
            HostDiagnosticsPrintMode.Text => new HostDiagnosticsEndpointRequest
            {
                Kind = HostDiagnosticsEndpointKind.Diagnostics,
                Format = HostDiagnosticsResponseFormat.Text,
            },
            HostDiagnosticsPrintMode.Json => new HostDiagnosticsEndpointRequest
            {
                Kind = HostDiagnosticsEndpointKind.Diagnostics,
                Format = HostDiagnosticsResponseFormat.Json,
            },
            _ => null,
        };

        return request is null
            ? string.Empty
            : HostRuntimeDiagnosticsEndpointHandler.Handle(snapshot, request).Body;
    }

    private static HostRuntimeDiagnosticsSnapshot CreateCurrentDiagnosticsSnapshot(
        HostRuntimeReloadCoordinator? reloadCoordinator,
        HostRuntimeComposition runtime,
        HostRuntimeSummary summary,
        HostLoadedConfig? loadedConfig,
        HostRuntimeStateCoordinator stateCoordinator,
        HostHttpNetworkControlPlaneModule? httpControlPlaneRuntimeModule)
    {
        if (reloadCoordinator is not null)
        {
            return HostRuntimeDiagnostics.CreateSnapshot(
                reloadCoordinator.CurrentComposition,
                stateCoordinator.Current,
                reloadCoordinator.CurrentActivation,
                reloadCoordinator.CurrentLoadedConfig,
                httpControlPlaneRuntimeModule?.CurrentStatus);
        }

        return HostRuntimeDiagnostics.CreateSnapshot(
            runtime,
            stateCoordinator.Current,
            CreateCurrentActivation(reloadCoordinator, runtime, summary, loadedConfig),
            loadedConfig,
            httpControlPlaneRuntimeModule?.CurrentStatus);
    }

    private static Func<HostManagementReloadResult>? CreateReloadAction(HostRuntimeReloadCoordinator? reloadCoordinator)
    {
        if (reloadCoordinator is null)
        {
            return null;
        }

        return () =>
        {
            try
            {
                var previousGeneration = reloadCoordinator.CurrentActivation.Generation;
                reloadCoordinator.ReloadFromDisk();
                var currentGeneration = reloadCoordinator.CurrentActivation.Generation;
                return new HostManagementReloadResult
                {
                    Accepted = currentGeneration >= previousGeneration,
                    Message = currentGeneration > previousGeneration
                        ? "Reload triggered."
                        : "Reload completed without generation change.",
                    PreviousGeneration = previousGeneration,
                    CurrentGeneration = currentGeneration,
                };
            }
            catch (Exception ex)
            {
                return new HostManagementReloadResult
                {
                    Accepted = false,
                    Message = $"Reload failed: {ex.Message}",
                    PreviousGeneration = reloadCoordinator.CurrentActivation.Generation,
                    CurrentGeneration = reloadCoordinator.CurrentActivation.Generation,
                };
            }
        };
    }

    private static Func<HostManagementHttpRuntimeRestartResult>? CreateHttpRuntimeRestartAction(
        Func<HostHttpNetworkControlPlaneModule?> httpRuntimeModuleAccessor)
    {
        return () =>
        {
            var module = httpRuntimeModuleAccessor();
            if (module is null)
            {
                return new HostManagementHttpRuntimeRestartResult
                {
                    Accepted = false,
                    Message = "HTTP runtime restart is not available.",
                    PreviousPhase = null,
                    CurrentPhase = null,
                };
            }

            return module.RestartAsync(CancellationToken.None).AsTask().GetAwaiter().GetResult();
        };
    }

    private static Func<string?, int?, HostManagementHttpRuntimeBindingMutationResult>? CreateHttpRuntimeBindingMutationAction(
        HostControlPlaneBindingCoordinator bindingCoordinator,
        Func<HostHttpNetworkControlPlaneModule?> httpRuntimeModuleAccessor)
    {
        return (bindAddress, port) =>
        {
            var module = httpRuntimeModuleAccessor();
            if (module is null)
            {
                return new HostManagementHttpRuntimeBindingMutationResult
                {
                    Accepted = false,
                    Message = "HTTP runtime binding mutation is not available.",
                    PreviousBindAddress = bindingCoordinator.Current.BindAddress,
                    PreviousPort = bindingCoordinator.Current.Port,
                    CurrentBindAddress = bindingCoordinator.Current.BindAddress,
                    CurrentPort = bindingCoordinator.Current.Port,
                    RuntimePhase = null,
                    RolledBack = false,
                };
            }

            return module.UpdateBindingAsync(bindAddress, port, CancellationToken.None).AsTask().GetAwaiter().GetResult();
        };
    }

    private static HostRuntimeActivation CreateCurrentActivation(
        HostRuntimeReloadCoordinator? reloadCoordinator,
        HostRuntimeComposition runtime,
        HostRuntimeSummary summary,
        HostLoadedConfig? loadedConfig)
    {
        if (reloadCoordinator is not null)
        {
            return reloadCoordinator.CurrentActivation;
        }

        return new HostRuntimeActivation
        {
            Generation = 0,
            ActivatedAt = DateTimeOffset.UtcNow,
            LoadedAt = loadedConfig?.Snapshot.LoadedAt,
            Composition = runtime,
            Summary = summary,
        };
    }
}

internal enum HostDiagnosticsPrintMode
{
    None,
    Text,
    Json,
}

internal sealed class ConsoleMihiraLogger : IMihiraLogger
{
    private static readonly object Gate = new();

    public void Trace(string message, IReadOnlyDictionary<string, object?>? fields = null) => Write("TRACE", message, null, fields);
    public void Debug(string message, IReadOnlyDictionary<string, object?>? fields = null) => Write("DEBUG", message, null, fields);
    public void Information(string message, IReadOnlyDictionary<string, object?>? fields = null) => Write("INFO ", message, null, fields);
    public void Warning(string message, IReadOnlyDictionary<string, object?>? fields = null) => Write("WARN ", message, null, fields);
    public void Error(string message, Exception? exception = null, IReadOnlyDictionary<string, object?>? fields = null) => Write("ERROR", message, exception, fields);

    private static void Write(string level, string message, Exception? ex, IReadOnlyDictionary<string, object?>? fields)
    {
        lock (Gate)
        {
            Console.Write($"[{DateTimeOffset.Now:O}] {level} {message}");
            if (fields is { Count: > 0 })
            {
                Console.Write(" | ");
                Console.Write(string.Join(", ", fields.Select(kv => $"{kv.Key}={kv.Value}")));
            }
            Console.WriteLine();
            if (ex is not null)
            {
                Console.WriteLine(ex);
            }
        }
    }
}
