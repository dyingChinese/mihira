using System.Net.Http.Headers;
using Mihira.Infrastructure.Abstractions;

namespace Mihira.Infrastructure.Networking;

public sealed class SimpleHttpService : IHttpService
{
    private readonly HttpClient _httpClient;

    public SimpleHttpService(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient();
        _httpClient.Timeout = TimeSpan.FromMinutes(10);
        _httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Mihira", "1.0"));
    }

    public async Task<string> GetStringAsync(string url, CancellationToken cancellationToken)
    {
        using var resp = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task DownloadFileAsync(string url, string destinationPath, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        using var resp = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();

        var contentLength = resp.Content.Headers.ContentLength;
        await using var input = await resp.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);

        var dir = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        await using var output = File.Open(destinationPath, FileMode.Create, FileAccess.Write, FileShare.Read);
        var buffer = new byte[81920];
        long totalRead = 0;
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            totalRead += read;
            if (contentLength.HasValue && contentLength.Value > 0 && progress is not null)
                progress.Report(totalRead * 1.0 / contentLength.Value);
        }

        progress?.Report(1);
    }
}

