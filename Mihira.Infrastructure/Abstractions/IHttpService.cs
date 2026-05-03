namespace Mihira.Infrastructure.Abstractions;

public interface IHttpService
{
    Task<string> GetStringAsync(string url, CancellationToken cancellationToken);
    Task DownloadFileAsync(string url, string destinationPath, IProgress<double>? progress, CancellationToken cancellationToken);
}

