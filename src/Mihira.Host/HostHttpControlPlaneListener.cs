namespace Mihira.Host;

internal sealed class HostHttpControlPlaneRequest
{
    public required string Method { get; init; }
    public required string Path { get; init; }
    public string? Accept { get; init; }
}

internal sealed class HostHttpControlPlaneResponse
{
    public required int StatusCode { get; init; }
    public required string ContentType { get; init; }
    public required string Body { get; init; }
}

internal sealed class HostHttpControlPlaneListener : IHostControlPlaneListener
{
    private readonly HostHttpControlPlaneServerLoop _serverLoop = new();

    public HostHttpControlPlaneListener(string name)
    {
        Name = name;
    }

    public string Name { get; }

    public ValueTask StartAsync(
        Func<HostControlPlaneTransportRequest, CancellationToken, ValueTask<HostControlPlaneTransportResponse>> handler,
        CancellationToken cancellationToken)
    {
        return _serverLoop.StartAsync(
            (request, ct) => DispatchAsync(request, handler, ct),
            cancellationToken);
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
        => _serverLoop.StopAsync(cancellationToken);

    public ValueTask DisposeAsync()
        => _serverLoop.DisposeAsync();

    public async ValueTask<HostHttpControlPlaneResponse> ProcessAsync(
        HostHttpControlPlaneRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await _serverLoop.SendAsync(request, cancellationToken);
    }

    private static async ValueTask<HostHttpControlPlaneResponse> DispatchAsync(
        HostHttpControlPlaneRequest request,
        Func<HostControlPlaneTransportRequest, CancellationToken, ValueTask<HostControlPlaneTransportResponse>> handler,
        CancellationToken cancellationToken)
    {
        var normalizedMethod = NormalizeMethod(request.Method);
        if (!IsMethodAllowed(request.Path, normalizedMethod))
        {
            return new HostHttpControlPlaneResponse
            {
                StatusCode = 405,
                ContentType = "text/plain; charset=utf-8",
                Body = "Method Not Allowed",
            };
        }

        var response = await handler(
            new HostControlPlaneTransportRequest
            {
                Path = request.Path,
                Accept = request.Accept,
            },
            cancellationToken);

        return new HostHttpControlPlaneResponse
        {
            StatusCode = response.StatusCode,
            ContentType = response.ContentType,
            Body = response.Body,
        };
    }

    private static string NormalizeMethod(string method)
        => string.IsNullOrWhiteSpace(method) ? "GET" : method.Trim().ToUpperInvariant();

    private static bool IsMethodAllowed(string path, string method)
    {
        if (HostManagementRouteMapper.TryMap(
                new HostManagementTransportRequest { Path = path },
                out var managementRequest)
            && managementRequest is not null)
        {
            return managementRequest.Operation switch
            {
                HostManagementOperation.ReloadTrigger
                    or HostManagementOperation.HttpRuntimeRestart
                    or HostManagementOperation.HttpRuntimeBindingUpdate
                    => string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase),
                _ => string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase),
            };
        }

        if (HostRuntimeDiagnosticsRouteMapper.TryMap(
                new HostDiagnosticsTransportRequest { Path = path },
                out _))
        {
            return string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase);
        }

        return string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase)
            || string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase);
    }
}
