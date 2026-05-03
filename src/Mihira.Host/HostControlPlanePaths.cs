namespace Mihira.Host;

internal static class HostControlPlanePaths
{
    public static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "/";
        }

        var normalized = path.Trim();
        if (!normalized.StartsWith('/'))
        {
            normalized = "/" + normalized;
        }

        return normalized.TrimEnd('/').Length == 0 ? "/" : normalized.TrimEnd('/');
    }

    public static (string path, string query) SplitPathAndQuery(string rawPath)
    {
        var normalized = string.IsNullOrWhiteSpace(rawPath) ? "/" : rawPath.Trim();
        var index = normalized.IndexOf('?');
        if (index < 0)
        {
            return (NormalizePath(normalized), string.Empty);
        }

        return (NormalizePath(normalized[..index]), normalized[(index + 1)..]);
    }
}

