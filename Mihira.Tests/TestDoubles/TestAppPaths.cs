using Mihira.Infrastructure.Abstractions;

namespace Mihira.Tests.TestDoubles;

public sealed class TestAppPaths : IAppPaths
{
    public TestAppPaths(string root)
    {
        AppDataRoot = root;
        SettingsFile = Path.Combine(root, "settings.json");
        SubscriptionsFile = Path.Combine(root, "subscriptions.json");
        DefaultConfigFile = Path.Combine(root, "config.yaml");
        KernelsDir = Path.Combine(root, "kernels");
        BackupsDir = Path.Combine(root, "backups");
        ProvidersDir = Path.Combine(root, "providers");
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

