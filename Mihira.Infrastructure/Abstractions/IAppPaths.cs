namespace Mihira.Infrastructure.Abstractions;

public interface IAppPaths
{
    string AppDataRoot { get; }
    string SettingsFile { get; }
    string SubscriptionsFile { get; }
    string DefaultConfigFile { get; }
    string KernelsDir { get; }
    string BackupsDir { get; }
    string ProvidersDir { get; }

    void EnsureCreated();
}

