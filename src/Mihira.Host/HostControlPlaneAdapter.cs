using Mihira.Core.Modularity;

namespace Mihira.Host;

internal enum HostControlPlaneRouteKind
{
    Diagnostics,
    Management,
    Unknown,
}

internal sealed class HostControlPlaneContext
{
    public required HostRuntimeDiagnosticsSnapshot DiagnosticsSnapshot { get; init; }
    public required HostManagementContext ManagementContext { get; init; }
}

internal sealed class HostControlPlaneTransportRequest
{
    public required string Path { get; init; }
    public string? Accept { get; init; }
}

internal sealed class HostControlPlaneTransportResponse
{
    public required int StatusCode { get; init; }
    public required string ContentType { get; init; }
    public required string Body { get; init; }
}

internal static class HostControlPlaneContextBuilder
{
    public static HostControlPlaneContext Build(
        HostRuntimeDiagnosticsSnapshot diagnosticsSnapshot,
        IReadOnlyList<IModule> modules,
        Func<HostManagementReloadResult>? reloadAction = null,
        HostControlPlaneBindingOptions? controlPlaneBinding = null,
        Func<HostManagementHttpRuntimeRestartResult>? httpRuntimeRestartAction = null,
        Func<string?, int?, HostManagementHttpRuntimeBindingMutationResult>? httpRuntimeBindingMutationAction = null)
    {
        return new HostControlPlaneContext
        {
            DiagnosticsSnapshot = diagnosticsSnapshot,
            ManagementContext = HostManagementContextBuilder.Build(
                diagnosticsSnapshot,
                modules,
                reloadAction,
                controlPlaneBinding,
                httpRuntimeRestartAction,
                httpRuntimeBindingMutationAction),
        };
    }
}

internal static class HostControlPlaneRouteMapper
{
    public static HostControlPlaneRouteKind Resolve(string path)
    {
        if (HostRuntimeDiagnosticsRouteMapper.TryMap(
                new HostDiagnosticsTransportRequest { Path = path },
                out _))
        {
            return HostControlPlaneRouteKind.Diagnostics;
        }

        if (HostManagementRouteMapper.TryMap(
                new HostManagementTransportRequest { Path = path },
                out _))
        {
            return HostControlPlaneRouteKind.Management;
        }

        return HostControlPlaneRouteKind.Unknown;
    }
}

internal static class HostControlPlaneTransportAdapter
{
    public static HostControlPlaneTransportResponse Handle(
        HostControlPlaneContext context,
        HostControlPlaneTransportRequest request)
    {
        return HostControlPlaneRouteMapper.Resolve(request.Path) switch
        {
            HostControlPlaneRouteKind.Diagnostics => FromDiagnostics(
                HostRuntimeDiagnosticsTransportAdapter.Handle(
                    context.DiagnosticsSnapshot,
                    new HostDiagnosticsTransportRequest
                    {
                        Path = request.Path,
                        Accept = request.Accept,
                    })),
            HostControlPlaneRouteKind.Management => FromManagement(
                HostManagementTransportAdapter.Handle(
                    context.ManagementContext,
                    new HostManagementTransportRequest
                    {
                        Path = request.Path,
                    })),
            _ => new HostControlPlaneTransportResponse
            {
                StatusCode = 404,
                ContentType = "text/plain; charset=utf-8",
                Body = "Not Found",
            },
        };
    }

    private static HostControlPlaneTransportResponse FromDiagnostics(HostDiagnosticsTransportResponse response)
    {
        return new HostControlPlaneTransportResponse
        {
            StatusCode = response.StatusCode,
            ContentType = response.ContentType,
            Body = response.Body,
        };
    }

    private static HostControlPlaneTransportResponse FromManagement(HostManagementTransportResponse response)
    {
        return new HostControlPlaneTransportResponse
        {
            StatusCode = response.StatusCode,
            ContentType = response.ContentType,
            Body = response.Body,
        };
    }
}
