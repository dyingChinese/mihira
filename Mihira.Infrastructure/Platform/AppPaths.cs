using Mihira.Infrastructure.Abstractions;

namespace Mihira.Infrastructure.Platform;

public sealed class AppPaths : IAppPaths
{
    public AppPaths(string appName = "Mihira")
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        AppDataRoot = Path.Combine(root, appName);
        SettingsFile = Path.Combine(AppDataRoot, "settings.json");
        SubscriptionsFile = Path.Combine(AppDataRoot, "subscriptions.json");
        DefaultConfigFile = Path.Combine(AppDataRoot, "config.yaml");
        KernelsDir = Path.Combine(AppDataRoot, "kernels");
        BackupsDir = Path.Combine(AppDataRoot, "backups");
        ProvidersDir = Path.Combine(AppDataRoot, "providers");
    }

    public string AppDataRoot { get; }
    public string SettingsFile { get; }
    public string SubscriptionsFile { get; }
    public string DefaultConfigFile { get; }
    public string KernelsDir { get; }
    public string BackupsDir { get; }
    public string ProvidersDir { get; }

    public void EnsureCreated()
    {
        Directory.CreateDirectory(AppDataRoot);
        Directory.CreateDirectory(KernelsDir);
        Directory.CreateDirectory(BackupsDir);
        Directory.CreateDirectory(ProvidersDir);
    }
}

