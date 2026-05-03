using Mihira.Protocols.Abstractions;

namespace Mihira.Protocols.Runtime;

internal static class ProtocolOptionReader
{
    public static string GetRequiredString(ProtocolDescriptor descriptor, string key)
    {
        if (!descriptor.Options.TryGetValue(key, out var value) || string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"Protocol option missing: {key}");
        }

        return value;
    }

    public static int GetRequiredInt(ProtocolDescriptor descriptor, string key)
    {
        var value = GetRequiredString(descriptor, key);
        if (!int.TryParse(value, out var result))
        {
            throw new InvalidOperationException($"Protocol option invalid int: {key}");
        }

        return result;
    }

    public static string? GetOptionalString(ProtocolDescriptor descriptor, string key)
        => descriptor.Options.TryGetValue(key, out var value) ? value : null;
}

