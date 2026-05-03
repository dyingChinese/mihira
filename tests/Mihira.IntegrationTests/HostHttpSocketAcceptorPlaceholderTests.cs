namespace Mihira.IntegrationTests;

public sealed class HostHttpSocketAcceptorPlaceholderTests
{
    [Xunit.Fact]
    public async Task HttpSocketAcceptor_Should_Return_503_When_Not_Started()
    {
        await using var acceptor = new Mihira.Host.HostHttpSocketAcceptorPlaceholder();

        var response = await acceptor.AcceptAsync(new Mihira.Host.HostRawHttpRequest
        {
            Method = "GET",
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        Assert.Equal(503, response.StatusCode);
        Assert.Equal("HTTP socket acceptor is not running", response.Body);
    }

    [Xunit.Fact]
    public async Task HttpSocketAcceptor_Should_Process_And_Write_Response()
    {
        await using var acceptor = new Mihira.Host.HostHttpSocketAcceptorPlaceholder();
        await acceptor.StartAsync(
            (exchange, _) =>
            {
                exchange.WriteResponse(new Mihira.Host.HostRawHttpResponse
                {
                    StatusCode = 200,
                    ContentType = "text/plain; charset=utf-8",
                    Body = $"{exchange.Request.Method}:{exchange.Request.Path}",
                });
                return ValueTask.CompletedTask;
            },
            CancellationToken.None);

        var response = await acceptor.AcceptAsync(new Mihira.Host.HostRawHttpRequest
        {
            Method = "GET",
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        Assert.Equal(200, response.StatusCode);
        Assert.Equal("GET:/diagnostics", response.Body);
    }

    [Xunit.Fact]
    public async Task HttpSocketAcceptor_Should_Return_500_When_No_Response_Written()
    {
        await using var acceptor = new Mihira.Host.HostHttpSocketAcceptorPlaceholder();
        await acceptor.StartAsync((_, _) => ValueTask.CompletedTask, CancellationToken.None);

        var response = await acceptor.AcceptAsync(new Mihira.Host.HostRawHttpRequest
        {
            Method = "GET",
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        Assert.Equal(500, response.StatusCode);
        Assert.Contains("no response written", response.Body);
    }

    [Xunit.Fact]
    public async Task HttpSocketAcceptor_Should_Return_500_When_Handler_Throws()
    {
        await using var acceptor = new Mihira.Host.HostHttpSocketAcceptorPlaceholder();
        await acceptor.StartAsync((_, _) => throw new InvalidOperationException("boom"), CancellationToken.None);

        var response = await acceptor.AcceptAsync(new Mihira.Host.HostRawHttpRequest
        {
            Method = "GET",
            Path = "/diagnostics",
            Accept = "text/plain",
        });

        Assert.Equal(500, response.StatusCode);
        Assert.Contains("boom", response.Body);
    }
}

