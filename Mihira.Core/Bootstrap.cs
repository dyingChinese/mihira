using Mihira.Core.Services;
using Mihira.Infrastructure.Abstractions;
using Mihira.Infrastructure.IO;
using Mihira.Infrastructure.Networking;
using Mihira.Infrastructure.Platform;
using Mihira.Infrastructure.ProcessManagement;
using Mihira.Infrastructure.SystemIntegration;

namespace Mihira.Core;

public static class Bootstrap
{
    public static async Task<AppServices> CreateAsync(CancellationToken cancellationToken)
    {
        IAppPaths paths = new AppPaths("Mihira");
        IFileSystem fs = new LocalFileSystem();
        IHttpService http = new SimpleHttpService();
        IProcessService process = new DefaultProcessService();

        ISystemProxyService proxy = new SystemProxyService();
        IAutoStartService autoStart = new AutoStartService();

        var settings = new SettingsService(paths, fs);
        await settings.LoadAsync(cancellationToken).ConfigureAwait(false);

        var subscriptions = new SubscriptionService(paths, fs);
        await subscriptions.LoadAsync(cancellationToken).ConfigureAwait(false);

        var config = new ConfigService(paths, fs);
        await config.EnsureDefaultConfigAsync(cancellationToken).ConfigureAwait(false);

        var logs = new LogService();
        var kernel = new KernelService(paths, fs, http, process, settings, config, logs);
        var update = new SubscriptionUpdateService(paths, fs, http, subscriptions, logs);
        var scheduler = new BackgroundScheduler(update, settings);
        var systemIntegration = new SystemIntegrationService(proxy, autoStart);

        var services = new AppServices(settings, subscriptions, config, logs, kernel, update, scheduler, systemIntegration);
        services.Scheduler.Start();
        return services;
    }
}
