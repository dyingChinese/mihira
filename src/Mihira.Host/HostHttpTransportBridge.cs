namespace Mihira.Host;

internal sealed class HostRawHttpRequest
{
    public required string Method { get; init; }
    public required string Path { get; init; }
    public string? Accept { get; init; }
}

internal sealed class HostRawHttpResponse
{
    public required int StatusCode { get; init; }
    public required string ContentType { get; init; }
    public required string Body { get; init; }
}

internal sealed class HostRawHttpExchange
{
    public required HostRawHttpRequest Request { get; init; }
    public HostRawHttpResponse? Response { get; private set; }

    public void WriteResponse(HostRawHttpResponse response)
    {
        Response = response;
    }
}

internal static class HostHttpTransportBridge
{
    public static async ValueTask<HostRawHttpResponse> ProcessAsync(
        HostRawHttpExchange exchange,
        HostHttpControlPlaneListener listener,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var response = await listener.ProcessAsync(
            new HostHttpControlPlaneRequest
            {
                Method = exchange.Request.Method,
                Path = exchange.Request.Path,
                Accept = exchange.Request.Accept,
            },
            cancellationToken);

        var rawResponse = new HostRawHttpResponse
        {
            StatusCode = response.StatusCode,
            ContentType = response.ContentType,
            Body = response.Body,
        };
        exchange.WriteResponse(rawResponse);
        return rawResponse;
    }
}

