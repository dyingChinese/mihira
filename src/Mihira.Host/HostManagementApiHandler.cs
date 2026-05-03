using System.Text.Json;

namespace Mihira.Host;

internal enum HostManagementOperation
{
    RuntimeInfo,
    ConfigMetadata,
    ModuleStatus,
    ReloadTrigger,
    HttpRuntimeStatus,
    HttpRuntimeBinding,
    HttpRuntimeRestart,
    HttpRuntimeBindingUpdate,
}

internal sealed class HostManagementRequest
{
    public required HostManagementOperation Operation { get; init; }
    public string? BindAddress { get; init; }
    public int? Port { get; init; }
}

internal sealed class HostManagementResponse
{
    public required int StatusCode { get; init; }
    public required string ContentType { get; init; }
    public required string Body { get; init; }
}

internal sealed class HostManagementContext
{
    public required HostRuntimeDiagnosticsSnapshot DiagnosticsSnapshot { get; init; }
    public required IReadOnlyList<HostManagedModuleSnapshot> Modules { get; init; }
    public HostControlPlaneBindingOptions? ControlPlaneBinding { get; init; }
    public Func<HostManagementReloadResult>? ReloadAction { get; init; }
    public Func<HostManagementHttpRuntimeRestartResult>? HttpRuntimeRestartAction { get; init; }
    public Func<string?, int?, HostManagementHttpRuntimeBindingMutationResult>? HttpRuntimeBindingMutationAction { get; init; }
}

internal enum HostManagedModulePhase
{
    Registered,
    Initialized,
    Started,
    Stopped,
    Unknown,
}

internal sealed class HostManagedModuleSnapshot
{
    public required string Name { get; init; }
    public required string Version { get; init; }
    public required HostManagedModulePhase Phase { get; init; }
}

internal sealed class HostManagementReloadResult
{
    public required bool Accepted { get; init; }
    public required string Message { get; init; }
    public long? PreviousGeneration { get; init; }
    public long? CurrentGeneration { get; init; }
}

internal sealed class HostManagementHttpRuntimeRestartResult
{
    public required bool Accepted { get; init; }
    public required string Message { get; init; }
    public string? PreviousPhase { get; init; }
    public string? CurrentPhase { get; init; }
}

internal sealed class HostManagementHttpRuntimeBindingMutationResult
{
    public required bool Accepted { get; init; }
    public required string Message { get; init; }
    public string? PreviousBindAddress { get; init; }
    public int? PreviousPort { get; init; }
    public string? CurrentBindAddress { get; init; }
    public int? CurrentPort { get; init; }
    public string? RuntimePhase { get; init; }
    public required bool RolledBack { get; init; }
}

internal static class HostManagementApiHandler
{
    public static HostManagementResponse Handle(
        HostManagementContext context,
        HostManagementRequest request)
    {
        return request.Operation switch
        {
            HostManagementOperation.RuntimeInfo => CreateRuntimeInfoResponse(context),
            HostManagementOperation.ConfigMetadata => CreateConfigMetadataResponse(context),
            HostManagementOperation.ModuleStatus => CreateModuleStatusResponse(context),
            HostManagementOperation.ReloadTrigger => CreateReloadTriggerResponse(context),
            HostManagementOperation.HttpRuntimeStatus => CreateHttpRuntimeStatusResponse(context),
            HostManagementOperation.HttpRuntimeBinding => CreateHttpRuntimeBindingResponse(context),
            HostManagementOperation.HttpRuntimeRestart => CreateHttpRuntimeRestartResponse(context),
            HostManagementOperation.HttpRuntimeBindingUpdate => CreateHttpRuntimeBindingUpdateResponse(context, request),
            _ => throw new InvalidOperationException($"Unsupported management operation: {request.Operation}"),
        };
    }

    private static HostManagementResponse CreateRuntimeInfoResponse(HostManagementContext context)
    {
        var document = HostRuntimeDiagnosticsRenderer.BuildDocument(context.DiagnosticsSnapshot);
        return JsonOk(document);
    }

    private static HostManagementResponse CreateConfigMetadataResponse(HostManagementContext context)
    {
        return JsonOk(context.DiagnosticsSnapshot.Config ?? new HostRuntimeConfigMetadataSnapshot());
    }

    private static HostManagementResponse CreateModuleStatusResponse(HostManagementContext context)
    {
        return JsonOk(context.Modules);
    }

    private static HostManagementResponse CreateReloadTriggerResponse(HostManagementContext context)
    {
        if (context.ReloadAction is null)
        {
            return JsonResponse(
                501,
                new HostManagementReloadResult
                {
                    Accepted = false,
                    Message = "Reload trigger is not available.",
                });
        }

        var result = context.ReloadAction();
        return JsonResponse(result.Accepted ? 202 : 409, result);
    }

    private static HostManagementResponse CreateHttpRuntimeStatusResponse(HostManagementContext context)
    {
        return JsonOk(HostHttpRuntimeContracts.ToDocument(context.DiagnosticsSnapshot.HttpRuntime) ?? new HostRuntimeHttpRuntimeDocument
        {
            Phase = HostHttpRuntimePhase.Stopped.ToString(),
            Acceptor = "unbound",
            Listener = "unbound",
            LastError = "http-runtime-unavailable",
            IsDraining = false,
            RestartCount = 0,
            LastRestartAttemptedAt = null,
            LastRestartCompletedAt = null,
            LastRestartSucceeded = null,
            LastRestartMessage = null,
            LastBindingMutationAttemptedAt = null,
            LastBindingMutationCompletedAt = null,
            LastBindingMutationSucceeded = null,
            LastBindingMutationRolledBack = false,
            LastBindingMutationMessage = null,
        });
    }

    private static HostManagementResponse CreateHttpRuntimeBindingResponse(HostManagementContext context)
    {
        return JsonOk(context.ControlPlaneBinding ?? new HostControlPlaneBindingOptions
        {
            Enabled = false,
            ListenerKind = HostControlPlaneListenerKind.None,
            BindAddress = null,
            Port = null,
            Source = "unbound",
        });
    }

    private static HostManagementResponse CreateHttpRuntimeRestartResponse(HostManagementContext context)
    {
        if (context.HttpRuntimeRestartAction is null)
        {
            return JsonResponse(
                501,
                new HostManagementHttpRuntimeRestartResult
                {
                    Accepted = false,
                    Message = "HTTP runtime restart is not available.",
                    PreviousPhase = context.DiagnosticsSnapshot.HttpRuntime?.Phase.ToString(),
                    CurrentPhase = context.DiagnosticsSnapshot.HttpRuntime?.Phase.ToString(),
                });
        }

        var result = context.HttpRuntimeRestartAction();
        return JsonResponse(result.Accepted ? 202 : 409, result);
    }

    private static HostManagementResponse CreateHttpRuntimeBindingUpdateResponse(
        HostManagementContext context,
        HostManagementRequest request)
    {
        if (context.HttpRuntimeBindingMutationAction is null)
        {
            return JsonResponse(
                501,
                new HostManagementHttpRuntimeBindingMutationResult
                {
                    Accepted = false,
                    Message = "HTTP runtime binding mutation is not available.",
                    PreviousBindAddress = context.ControlPlaneBinding?.BindAddress,
                    PreviousPort = context.ControlPlaneBinding?.Port,
                    CurrentBindAddress = context.ControlPlaneBinding?.BindAddress,
                    CurrentPort = context.ControlPlaneBinding?.Port,
                    RuntimePhase = context.DiagnosticsSnapshot.HttpRuntime?.Phase.ToString(),
                    RolledBack = false,
                });
        }

        var result = context.HttpRuntimeBindingMutationAction(request.BindAddress, request.Port);
        return JsonResponse(result.Accepted ? 202 : 409, result);
    }

    private static HostManagementResponse JsonOk<T>(T value)
        => JsonResponse(200, value);

    private static HostManagementResponse JsonResponse<T>(int statusCode, T value)
    {
        return new HostManagementResponse
        {
            StatusCode = statusCode,
            ContentType = "application/json; charset=utf-8",
            Body = JsonSerializer.Serialize(value, new JsonSerializerOptions
            {
                WriteIndented = true,
            }),
        };
    }
}
