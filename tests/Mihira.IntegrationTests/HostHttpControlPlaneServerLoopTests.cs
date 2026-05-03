namespace Mihira.IntegrationTests;

public sealed class HostHttpControlPlaneServerLoopTests
{
    [Xunit.Fact]
    public async Task HttpServerLoop_Should_Return_503_When_Not_Started()
    {
        await using var loop = new Mihira.Host.HostHttpControlPlaneServerLoop();

        var response = await loop.SendAsync(new Mihira.Host.HostHttpControlPlaneRequest
        {
            Method = "GET",
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        Assert.Equal(503, response.StatusCode);
        Assert.Equal("HTTP control plane listener is not running", response.Body);
    }

    [Xunit.Fact]
    public async Task HttpServerLoop_Should_Dispatch_Request_After_Start()
    {
        await using var loop = new Mihira.Host.HostHttpControlPlaneServerLoop();
        await loop.StartAsync(
            (request, _) => ValueTask.FromResult(new Mihira.Host.HostHttpControlPlaneResponse
            {
                StatusCode = 200,
                ContentType = "text/plain; charset=utf-8",
                Body = $"{request.Method}:{request.Path}",
            }),
            CancellationToken.None);

        var response = await loop.SendAsync(new Mihira.Host.HostHttpControlPlaneRequest
        {
            Method = "GET",
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        Assert.Equal(200, response.StatusCode);
        Assert.Equal("GET:/diagnostics", response.Body);
    }

    [Xunit.Fact]
    public async Task HttpServerLoop_Should_Stop_Accepting_New_Requests_After_Stop()
    {
        await using var loop = new Mihira.Host.HostHttpControlPlaneServerLoop();
        await loop.StartAsync(
            (_, _) => ValueTask.FromResult(new Mihira.Host.HostHttpControlPlaneResponse
            {
                StatusCode = 200,
                ContentType = "text/plain; charset=utf-8",
                Body = "ok",
            }),
            CancellationToken.None);

        await loop.StopAsync(CancellationToken.None);

        var response = await loop.SendAsync(new Mihira.Host.HostHttpControlPlaneRequest
        {
            Method = "GET",
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        Assert.Equal(503, response.StatusCode);
        Assert.Equal("HTTP control plane listener is not running", response.Body);
    }

    [Xunit.Fact]
    public async Task HttpServerLoop_Should_Convert_Handler_Exception_To_500()
    {
        await using var loop = new Mihira.Host.HostHttpControlPlaneServerLoop();
        await loop.StartAsync(
            (_, _) => throw new InvalidOperationException("boom"),
            CancellationToken.None);

        var response = await loop.SendAsync(new Mihira.Host.HostHttpControlPlaneRequest
        {
            Method = "GET",
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        Assert.Equal(500, response.StatusCode);
        Assert.Contains("Internal Server Error", response.Body);
        Assert.Contains("boom", response.Body);
    }
}

