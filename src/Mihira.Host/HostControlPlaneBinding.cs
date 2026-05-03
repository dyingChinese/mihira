using Mihira.Config.Models.Runtime;

namespace Mihira.Host;

internal enum HostControlPlaneListenerKind
{
    None,
    InMemory,
    HttpPlaceholder,
    HttpRuntime,
}

internal sealed class HostControlPlaneBindingOptions
{
    public required bool Enabled { get; init; }
    public required HostControlPlaneListenerKind ListenerKind { get; init; }
    public string? BindAddress { get; init; }
    public int? Port { get; init; }
    public required string Source { get; init; }
}

internal sealed class HostControlPlaneBindingValidationResult
{
    public required bool IsValid { get; init; }
    public string? Reason { get; init; }
}

internal static class HostControlPlaneBindingResolver
{
    public static HostControlPlaneBindingOptions Resolve(
        IReadOnlyList<string> args,
        HostLoadedConfig? loadedConfig)
    {
        if (HasArg(args, "--disable-control-plane"))
        {
            return Disabled("cli");
        }

        var cliKind = ParseCliListenerKind(args);
        var cliBindAddress = ParseCliValue(args, "--control-plane-bind");
        var cliPortText = ParseCliValue(args, "--control-plane-port");
        var cliPort = int.TryParse(cliPortText, out var parsedPort) ? parsedPort : (int?)null;

        if (cliKind is not null)
        {
            return cliKind switch
            {
                HostControlPlaneListenerKind.InMemory => new HostControlPlaneBindingOptions
                {
                    Enabled = true,
                    ListenerKind = HostControlPlaneListenerKind.InMemory,
                    BindAddress = cliBindAddress ?? "in-memory",
                    Port = cliPort,
                    Source = "cli",
                },
                HostControlPlaneListenerKind.HttpPlaceholder => new HostControlPlaneBindingOptions
                {
                    Enabled = true,
                    ListenerKind = HostControlPlaneListenerKind.HttpPlaceholder,
                    BindAddress = cliBindAddress ?? "127.0.0.1",
                    Port = cliPort ?? 9090,
                    Source = "cli",
                },
                HostControlPlaneListenerKind.HttpRuntime => new HostControlPlaneBindingOptions
                {
                    Enabled = true,
                    ListenerKind = HostControlPlaneListenerKind.HttpRuntime,
                    BindAddress = cliBindAddress ?? "127.0.0.1",
                    Port = cliPort ?? 9090,
                    Source = "cli",
                },
                _ => Disabled("cli"),
            };
        }

        var externalController = loadedConfig?.Config.Controller.ExternalController;
        if (TryParseExternalController(externalController, out var bindAddress, out var port))
        {
            return new HostControlPlaneBindingOptions
            {
                Enabled = true,
                ListenerKind = HostControlPlaneListenerKind.HttpRuntime,
                BindAddress = bindAddress,
                Port = port,
                Source = "config",
            };
        }

        return Disabled("default");
    }

    private static HostControlPlaneBindingOptions Disabled(string source)
        => new()
        {
            Enabled = false,
            ListenerKind = HostControlPlaneListenerKind.None,
            BindAddress = null,
            Port = null,
            Source = source,
        };

    private static HostControlPlaneListenerKind? ParseCliListenerKind(IReadOnlyList<string> args)
    {
        foreach (var arg in args)
        {
            if (string.Equals(arg, "--control-plane-in-memory", StringComparison.OrdinalIgnoreCase))
            {
                return HostControlPlaneListenerKind.InMemory;
            }

            if (string.Equals(arg, "--control-plane-http", StringComparison.OrdinalIgnoreCase))
            {
                return HostControlPlaneListenerKind.HttpRuntime;
            }

            if (string.Equals(arg, "--control-plane-http-placeholder", StringComparison.OrdinalIgnoreCase))
            {
                return HostControlPlaneListenerKind.HttpPlaceholder;
            }
        }

        return null;
    }

    private static string? ParseCliValue(IReadOnlyList<string> args, string key)
    {
        for (var i = 0; i < args.Count; i++)
        {
            if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
            {
                return i + 1 < args.Count ? args[i + 1] : null;
            }
        }

        return null;
    }

    private static bool HasArg(IReadOnlyList<string> args, string key)
        => args.Any(arg => string.Equals(arg, key, StringComparison.OrdinalIgnoreCase));

    internal static bool TryParseExternalController(
        string? externalController,
        out string bindAddress,
        out int port)
    {
        bindAddress = string.Empty;
        port = 0;

        if (string.IsNullOrWhiteSpace(externalController))
        {
            return false;
        }

        var candidate = externalController.Contains("://", StringComparison.OrdinalIgnoreCase)
            ? externalController
            : $"http://{externalController}";

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri) || uri.Port <= 0)
        {
            return false;
        }

        bindAddress = uri.Host;
        port = uri.Port;
        return true;
    }
}

internal static class HostControlPlaneListenerFactory
{
    public static IReadOnlyList<IHostControlPlaneListener> CreateListeners(HostControlPlaneBindingOptions options)
    {
        if (!options.Enabled)
        {
            return [];
        }

        return options.ListenerKind switch
        {
            HostControlPlaneListenerKind.InMemory =>
            [
                new InMemoryHostControlPlaneListener($"control-plane:{options.BindAddress ?? "in-memory"}"),
            ],
            HostControlPlaneListenerKind.HttpPlaceholder =>
            [
                new HostHttpControlPlaneListener($"{options.BindAddress ?? "127.0.0.1"}:{options.Port ?? 9090}"),
            ],
            HostControlPlaneListenerKind.HttpRuntime =>
            [
                new HostHttpControlPlaneListener($"{options.BindAddress ?? "127.0.0.1"}:{options.Port ?? 9090}"),
            ],
            _ => [],
        };
    }
}

internal static class HostControlPlaneBindingValidator
{
    public static HostControlPlaneBindingValidationResult Validate(HostControlPlaneBindingOptions options)
    {
        if (!options.Enabled || options.ListenerKind == HostControlPlaneListenerKind.None)
        {
            return new HostControlPlaneBindingValidationResult
            {
                IsValid = true,
                Reason = null,
            };
        }

        if (options.ListenerKind is HostControlPlaneListenerKind.HttpPlaceholder or HostControlPlaneListenerKind.HttpRuntime)
        {
            if (string.IsNullOrWhiteSpace(options.BindAddress))
            {
                return Invalid("Control-plane HTTP binding requires a bind address.");
            }

            if (options.Port is null or <= 0 or > 65535)
            {
                return Invalid("Control-plane HTTP binding requires a valid port in range 1-65535.");
            }
        }

        return new HostControlPlaneBindingValidationResult
        {
            IsValid = true,
            Reason = null,
        };
    }

    private static HostControlPlaneBindingValidationResult Invalid(string reason)
        => new()
        {
            IsValid = false,
            Reason = reason,
        };
}
