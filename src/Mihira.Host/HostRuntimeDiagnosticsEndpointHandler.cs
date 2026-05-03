using System.Text.Json;

namespace Mihira.Host;

internal enum HostDiagnosticsEndpointKind
{
    Diagnostics,
    Health,
    Readiness,
}

internal enum HostDiagnosticsResponseFormat
{
    Text,
    Json,
}

internal sealed class HostDiagnosticsEndpointRequest
{
    public required HostDiagnosticsEndpointKind Kind { get; init; }
    public required HostDiagnosticsResponseFormat Format { get; init; }
}

internal sealed class HostDiagnosticsEndpointResponse
{
    public required int StatusCode { get; init; }
    public required string ContentType { get; init; }
    public required string Body { get; init; }
}

internal static class HostRuntimeDiagnosticsEndpointHandler
{
    public static HostDiagnosticsEndpointResponse Handle(
        HostRuntimeDiagnosticsSnapshot snapshot,
        HostDiagnosticsEndpointRequest request)
    {
        return request.Kind switch
        {
            HostDiagnosticsEndpointKind.Diagnostics => CreateDiagnosticsResponse(snapshot, request.Format),
            HostDiagnosticsEndpointKind.Health => CreateHealthResponse(snapshot),
            HostDiagnosticsEndpointKind.Readiness => CreateReadinessResponse(snapshot),
            _ => throw new InvalidOperationException($"Unsupported diagnostics endpoint kind: {request.Kind}"),
        };
    }

    private static HostDiagnosticsEndpointResponse CreateDiagnosticsResponse(
        HostRuntimeDiagnosticsSnapshot snapshot,
        HostDiagnosticsResponseFormat format)
    {
        return format switch
        {
            HostDiagnosticsResponseFormat.Text => new HostDiagnosticsEndpointResponse
            {
                StatusCode = 200,
                ContentType = "text/plain; charset=utf-8",
                Body = HostRuntimeDiagnosticsRenderer.RenderText(snapshot),
            },
            HostDiagnosticsResponseFormat.Json => new HostDiagnosticsEndpointResponse
            {
                StatusCode = 200,
                ContentType = "application/json; charset=utf-8",
                Body = HostRuntimeDiagnosticsRenderer.RenderJson(snapshot),
            },
            _ => throw new InvalidOperationException($"Unsupported diagnostics response format: {format}"),
        };
    }

    private static HostDiagnosticsEndpointResponse CreateHealthResponse(HostRuntimeDiagnosticsSnapshot snapshot)
    {
        var statusCode = snapshot.Health.IsHealthy ? 200 : 503;
        return new HostDiagnosticsEndpointResponse
        {
            StatusCode = statusCode,
            ContentType = "application/json; charset=utf-8",
            Body = JsonSerializer.Serialize(new HostRuntimeHealthEndpointDocument
            {
                Level = snapshot.Health.Level.ToString(),
                Healthy = snapshot.Health.IsHealthy,
                Ready = snapshot.Health.IsReady,
                Phase = snapshot.Health.Phase.ToString(),
                Generation = snapshot.Health.Generation,
                Reason = snapshot.Health.Reason,
                HttpRuntime = HostHttpRuntimeContracts.ToDocument(snapshot.HttpRuntime),
            }, new JsonSerializerOptions
            {
                WriteIndented = true,
            }),
        };
    }

    private static HostDiagnosticsEndpointResponse CreateReadinessResponse(HostRuntimeDiagnosticsSnapshot snapshot)
    {
        var statusCode = snapshot.Health.IsReady ? 200 : 503;
        return new HostDiagnosticsEndpointResponse
        {
            StatusCode = statusCode,
            ContentType = "application/json; charset=utf-8",
            Body = JsonSerializer.Serialize(new HostRuntimeReadinessEndpointDocument
            {
                Ready = snapshot.Health.IsReady,
                Healthy = snapshot.Health.IsHealthy,
                Phase = snapshot.Health.Phase.ToString(),
                Generation = snapshot.Health.Generation,
                Reason = snapshot.Health.Reason,
                HttpRuntime = HostHttpRuntimeContracts.ToDocument(snapshot.HttpRuntime),
            }, new JsonSerializerOptions
            {
                WriteIndented = true,
            }),
        };
    }
}

internal sealed class HostRuntimeHealthEndpointDocument
{
    public required string Level { get; init; }
    public required bool Healthy { get; init; }
    public required bool Ready { get; init; }
    public required string Phase { get; init; }
    public required long Generation { get; init; }
    public string? Reason { get; init; }
    public HostRuntimeHttpRuntimeDocument? HttpRuntime { get; init; }
}

internal sealed class HostRuntimeReadinessEndpointDocument
{
    public required bool Ready { get; init; }
    public required bool Healthy { get; init; }
    public required string Phase { get; init; }
    public required long Generation { get; init; }
    public string? Reason { get; init; }
    public HostRuntimeHttpRuntimeDocument? HttpRuntime { get; init; }
}
