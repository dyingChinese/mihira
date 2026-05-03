namespace Mihira.Core.Services;

public sealed class BackgroundScheduler : IAsyncDisposable
{
    private readonly SubscriptionUpdateService _update;
    private readonly SettingsService _settings;

    private CancellationTokenSource? _cts;
    private Task? _loop;

    public BackgroundScheduler(SubscriptionUpdateService update, SettingsService settings)
    {
        _update = update;
        _settings = settings;
    }

    public void Start()
    {
        Stop();
        _cts = new CancellationTokenSource();
        _loop = Task.Run(() => LoopAsync(_cts.Token));
    }

    public void Stop()
    {
        try
        {
            _cts?.Cancel();
        }
        catch
        {
        }
    }

    private async Task LoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var hours = _settings.Current.SubscriptionUpdateHours;
            if (hours <= 0)
                hours = 12;

            using var timer = new PeriodicTimer(TimeSpan.FromHours(hours));
            try
            {
                await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            try
            {
                await _update.更新全部Async(cancellationToken).ConfigureAwait(false);
            }
            catch
            {
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        Stop();
        if (_loop is not null)
        {
            try { await _loop.ConfigureAwait(false); } catch { }
        }
        _cts?.Dispose();
    }
}

