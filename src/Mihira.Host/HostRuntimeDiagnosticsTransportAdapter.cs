namespace Mihira.Host;

internal sealed class HostDiagnosticsTransportRequest
{
    public required string Path { get; init; }
    public string? Accept { get; init; }
}

internal sealed class HostDiagnosticsTransportResponse
{
    public required int StatusCode { get; init; }
    public required string ContentType { get; init; }
    public required string Body { get; init; }
}

internal static class HostRuntimeDiagnosticsRouteMapper
{
    public static bool TryMap(
        HostDiagnosticsTransportRequest request,
        out HostDiagnosticsEndpointRequest? endpointRequest)
    {
        var (path, _) = HostControlPlanePaths.SplitPathAndQuery(request.Path);
        endpointRequest = path switch
        {
            "/diagnostics" => new HostDiagnosticsEndpointRequest
            {
                Kind = HostDiagnosticsEndpointKind.Diagnostics,
                Format = ResolveDiagnosticsFormat(request.Accept),
            },
            "/diagnostics/text" => new HostDiagnosticsEndpointRequest
            {
                Kind = HostDiagnosticsEndpointKind.Diagnostics,
                Format = HostDiagnosticsResponseFormat.Text,
            },
            "/diagnostics/json" => new HostDiagnosticsEndpointRequest
            {
                Kind = HostDiagnosticsEndpointKind.Diagnostics,
                Format = HostDiagnosticsResponseFormat.Json,
            },
            "/health" => new HostDiagnosticsEndpointRequest
            {
                Kind = HostDiagnosticsEndpointKind.Health,
                Format = HostDiagnosticsResponseFormat.Json,
            },
            "/ready" or "/readiness" => new HostDiagnosticsEndpointRequest
            {
                Kind = HostDiagnosticsEndpointKind.Readiness,
                Format = HostDiagnosticsResponseFormat.Json,
            },
            _ => null,
        };

        return endpointRequest is not null;
    }
    private static HostDiagnosticsResponseFormat ResolveDiagnosticsFormat(string? accept)
    {
        if (!string.IsNullOrWhiteSpace(accept)
            && accept.Contains("text/plain", StringComparison.OrdinalIgnoreCase))
        {
            return HostDiagnosticsResponseFormat.Text;
        }

        return HostDiagnosticsResponseFormat.Json;
    }
}

internal static class HostRuntimeDiagnosticsTransportAdapter
{
    public static HostDiagnosticsTransportResponse Handle(
        HostRuntimeDiagnosticsSnapshot snapshot,
        HostDiagnosticsTransportRequest request)
    {
        if (!HostRuntimeDiagnosticsRouteMapper.TryMap(request, out var endpointRequest)
            || endpointRequest is null)
        {
            return new HostDiagnosticsTransportResponse
            {
                StatusCode = 404,
                ContentType = "text/plain; charset=utf-8",
                Body = "Not Found",
            };
        }

        var endpointResponse = HostRuntimeDiagnosticsEndpointHandler.Handle(snapshot, endpointRequest);
        return new HostDiagnosticsTransportResponse
        {
            StatusCode = endpointResponse.StatusCode,
            ContentType = endpointResponse.ContentType,
            Body = endpointResponse.Body,
        };
    }
}
