using Mihira.Config.Providers;
using Mihira.Config.Snapshots;
using Mihira.Core.Config;
using Mihira.Core.Logging;

namespace Mihira.Host;

/// <summary>
/// Host 配置热重载协调器骨架。
/// </summary>
internal sealed class HostRuntimeReloadCoordinator : IDisposable
{
    private readonly object _gate = new();
    private readonly IMihiraLogger _logger;
    private readonly string _configPath;
    private readonly InMemoryConfigProvider _configProvider;
    private readonly HostRuntimeSwitchCoordinator _switchCoordinator;
    private FileSystemWatcher? _watcher;

    public HostRuntimeReloadCoordinator(string configPath, IMihiraLogger logger)
        : this(HostConfigLoader.LoadFromPath(configPath), logger)
    {
    }

    public HostRuntimeReloadCoordinator(HostLoadedConfig loadedConfig, IMihiraLogger logger)
    {
        _logger = logger;
        CurrentLoadedConfig = loadedConfig;
        _configPath = CurrentLoadedConfig.Path;
        _configProvider = new InMemoryConfigProvider(CurrentLoadedConfig.Snapshot);
        _configProvider.Changed += OnConfigChanged;
        _switchCoordinator = new HostRuntimeSwitchCoordinator(
            HostRuntimeBootstrap.CreateFromConfig(CurrentLoadedConfig.Config, _logger),
            _logger);
    }

    public event EventHandler<HostRuntimeReloadedEventArgs>? Reloaded;

    public string ConfigPath => _configPath;
    public IConfigProvider ConfigProvider => _configProvider;
    public HostRuntimeActivation CurrentActivation => _switchCoordinator.Current;
    public HostRuntimeStateCoordinator? StateCoordinator { get; set; }
    public HostLoadedConfig CurrentLoadedConfig { get; private set; }
    public HostRuntimeComposition CurrentComposition => _switchCoordinator.Current.Composition;

    public void ReloadFromDisk()
    {
        var rawText = HostConfigLoader.ReadRawText(_configPath);
        var formatHint = HostConfigLoader.ResolveFormatHint(_configPath);
        _configProvider.ReloadFromText(rawText, formatHint);
    }

    public void StartWatching()
    {
        if (_watcher is not null)
        {
            return;
        }

        var directory = Path.GetDirectoryName(_configPath)
            ?? throw new InvalidOperationException("配置文件目录不存在。");
        var fileName = Path.GetFileName(_configPath);

        _watcher = new FileSystemWatcher(directory, fileName)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
            EnableRaisingEvents = true,
        };
        _watcher.Changed += OnWatcherTriggered;
        _watcher.Created += OnWatcherTriggered;
        _watcher.Renamed += OnWatcherTriggered;
    }

    public void Dispose()
    {
        _configProvider.Changed -= OnConfigChanged;

        if (_watcher is not null)
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Changed -= OnWatcherTriggered;
            _watcher.Created -= OnWatcherTriggered;
            _watcher.Renamed -= OnWatcherTriggered;
            _watcher.Dispose();
            _watcher = null;
        }
    }

    private void OnWatcherTriggered(object sender, FileSystemEventArgs e)
    {
        try
        {
            ReloadFromDisk();
        }
        catch (Exception ex)
        {
            _logger.Error("Host config reload failed.", ex, new Dictionary<string, object?>
            {
                ["configPath"] = _configPath,
            });
        }
    }

    private void OnConfigChanged(object? sender, ConfigChangedEventArgs e)
    {
        if (e.NewSnapshot is not MihomoConfigSnapshot newSnapshot)
        {
            throw new InvalidOperationException("新的配置快照类型不受支持。");
        }

        var previousActivation = _switchCoordinator.Current;
        StateCoordinator?.TransitionTo(HostRuntimePhase.Switching, previousActivation, "config-reload");
        var newLoadedConfig = new HostLoadedConfig
        {
            Path = _configPath,
            Snapshot = newSnapshot,
            Config = newSnapshot.ConfigModel,
        };
        var newComposition = HostRuntimeBootstrap.CreateFromConfig(newLoadedConfig.Config, _logger);
        var nextActivation = _switchCoordinator.PrepareNext(newComposition);
        var switchResult = _switchCoordinator.Commit(nextActivation);

        lock (_gate)
        {
            CurrentLoadedConfig = newLoadedConfig;
        }

        StateCoordinator?.TransitionTo(HostRuntimePhase.Running, switchResult.Current, "config-reload-applied");
        var snapshot = StateCoordinator is null
            ? null
            : HostRuntimeDiagnostics.CreateSnapshot(
                switchResult.Current.Composition,
                StateCoordinator.Current,
                switchResult.Current,
                CurrentLoadedConfig);

        _logger.Information("Host runtime reloaded.", new Dictionary<string, object?>(HostRuntimeDiagnostics.ToLogFields(switchResult.Current.Summary), StringComparer.OrdinalIgnoreCase)
        {
            ["configPath"] = _configPath,
            ["previousConfigLoadedAt"] = e.OldSnapshot.LoadedAt,
            ["configLoadedAt"] = e.NewSnapshot.LoadedAt,
            ["previousGeneration"] = switchResult.Previous.Generation,
            ["currentGeneration"] = switchResult.Current.Generation,
        });
        if (snapshot is not null)
        {
            _logger.Information("Host runtime snapshot updated.", HostRuntimeDiagnostics.ToLogFields(snapshot));
        }

        Reloaded?.Invoke(this, new HostRuntimeReloadedEventArgs
        {
            ConfigPath = _configPath,
            OldSnapshot = e.OldSnapshot,
            NewSnapshot = e.NewSnapshot,
            PreviousActivation = switchResult.Previous,
            CurrentActivation = switchResult.Current,
            CurrentDiagnosticsSnapshot = snapshot,
        });
    }
}

internal sealed class HostRuntimeReloadedEventArgs : EventArgs
{
    public required string ConfigPath { get; init; }
    public required IConfigSnapshot OldSnapshot { get; init; }
    public required IConfigSnapshot NewSnapshot { get; init; }
    public required HostRuntimeActivation PreviousActivation { get; init; }
    public required HostRuntimeActivation CurrentActivation { get; init; }
    public HostRuntimeDiagnosticsSnapshot? CurrentDiagnosticsSnapshot { get; init; }
}
