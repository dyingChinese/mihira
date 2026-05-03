namespace Mihira.Host;

internal sealed class HostManagementTransportRequest
{
    public required string Path { get; init; }
}

internal sealed class HostManagementTransportResponse
{
    public required int StatusCode { get; init; }
    public required string ContentType { get; init; }
    public required string Body { get; init; }
}

internal static class HostManagementRouteMapper
{
    public static bool TryMap(
        HostManagementTransportRequest request,
        out HostManagementRequest? managementRequest)
    {
        var (path, query) = HostControlPlanePaths.SplitPathAndQuery(request.Path);
        managementRequest = path switch
        {
            "/api/runtime" => new HostManagementRequest
            {
                Operation = HostManagementOperation.RuntimeInfo,
            },
            "/api/config" => new HostManagementRequest
            {
                Operation = HostManagementOperation.ConfigMetadata,
            },
            "/api/modules" => new HostManagementRequest
            {
                Operation = HostManagementOperation.ModuleStatus,
            },
            "/api/reload" => new HostManagementRequest
            {
                Operation = HostManagementOperation.ReloadTrigger,
            },
            "/api/http-runtime" => new HostManagementRequest
            {
                Operation = HostManagementOperation.HttpRuntimeStatus,
            },
            "/api/http-runtime/binding" => new HostManagementRequest
            {
                Operation = HostManagementOperation.HttpRuntimeBinding,
            },
            "/api/http-runtime/restart" => new HostManagementRequest
            {
                Operation = HostManagementOperation.HttpRuntimeRestart,
            },
            "/api/http-runtime/binding/update" => new HostManagementRequest
            {
                Operation = HostManagementOperation.HttpRuntimeBindingUpdate,
                BindAddress = GetQueryValue(query, "bind"),
                Port = ParseNullableInt(GetQueryValue(query, "port")),
            },
            _ => null,
        };

        return managementRequest is not null;
    }
    private static string? GetQueryValue(string query, string key)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return null;
        }

        foreach (var part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = part.Split('=', 2);
            if (pair.Length == 0)
            {
                continue;
            }

            if (string.Equals(Uri.UnescapeDataString(pair[0]), key, StringComparison.OrdinalIgnoreCase))
            {
                return pair.Length > 1 ? Uri.UnescapeDataString(pair[1]) : null;
            }
        }

        return null;
    }

    private static int? ParseNullableInt(string? value)
        => int.TryParse(value, out var parsed) ? parsed : null;
}

internal static class HostManagementTransportAdapter
{
    public static HostManagementTransportResponse Handle(
        HostManagementContext context,
        HostManagementTransportRequest request)
    {
        if (!HostManagementRouteMapper.TryMap(request, out var managementRequest)
            || managementRequest is null)
        {
            return new HostManagementTransportResponse
            {
                StatusCode = 404,
                ContentType = "text/plain; charset=utf-8",
                Body = "Not Found",
            };
        }

        var response = HostManagementApiHandler.Handle(context, managementRequest);
        return new HostManagementTransportResponse
        {
            StatusCode = response.StatusCode,
            ContentType = response.ContentType,
            Body = response.Body,
        };
    }
}
