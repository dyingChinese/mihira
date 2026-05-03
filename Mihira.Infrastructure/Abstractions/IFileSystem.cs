namespace Mihira.Infrastructure.Abstractions;

public interface IFileSystem
{
    bool FileExists(string path);
    bool DirectoryExists(string path);
    void CreateDirectory(string path);
    Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken);
    Task WriteAllTextAsync(string path, string content, CancellationToken cancellationToken);
    Task CopyFileAsync(string sourcePath, string destPath, bool overwrite, CancellationToken cancellationToken);
    long GetFileLength(string path);
    Task<byte[]> ReadAllBytesAsync(string path, CancellationToken cancellationToken);
    Task WriteAllBytesAsync(string path, byte[] bytes, CancellationToken cancellationToken);
    IEnumerable<string> EnumerateFiles(string path, string searchPattern);
    void DeleteFile(string path);
}

