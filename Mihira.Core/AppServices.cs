using Mihira.Core.Services;

namespace Mihira.Core;

public sealed class AppServices : IAsyncDisposable
{
    public AppServices(
        SettingsService settings,
        SubscriptionService subscriptions,
        ConfigService config,
        LogService logs,
        KernelService kernel,
        SubscriptionUpdateService subscriptionUpdate,
        BackgroundScheduler scheduler,
        SystemIntegrationService systemIntegration)
    {
        Settings = settings;
        Subscriptions = subscriptions;
        Config = config;
        Logs = logs;
        Kernel = kernel;
        SubscriptionUpdate = subscriptionUpdate;
        Scheduler = scheduler;
        SystemIntegration = systemIntegration;
    }

    public SettingsService Settings { get; }
    public SubscriptionService Subscriptions { get; }
    public ConfigService Config { get; }
    public LogService Logs { get; }
    public KernelService Kernel { get; }
    public SubscriptionUpdateService SubscriptionUpdate { get; }
    public BackgroundScheduler Scheduler { get; }
    public SystemIntegrationService SystemIntegration { get; }

    public async ValueTask DisposeAsync()
    {
        await Scheduler.DisposeAsync().ConfigureAwait(false);
    }
}

