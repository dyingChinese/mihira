using Mihira.Config.Loaders;
using Mihira.Core.Config;

namespace Mihira.Config.Providers;

/// <summary>
/// 内存型配置提供器。
/// <para>
/// 用于 Host 在启动阶段装载配置，以及后续热重载时原子替换快照。
/// </para>
/// </summary>
public sealed class InMemoryConfigProvider : IConfigProvider
{
    private readonly object _gate = new();
    private IConfigSnapshot _current;

    public InMemoryConfigProvider(IConfigSnapshot initialSnapshot)
    {
        _current = initialSnapshot;
    }

    public event EventHandler<ConfigChangedEventArgs>? Changed;

    public IConfigSnapshot GetSnapshot()
    {
        lock (_gate)
        {
            return _current;
        }
    }

    public void ReloadFromText(string rawText, string formatHint)
    {
        var loader = new MihomoCompatibleConfigLoader();
        var newSnapshot = loader.LoadFromText(rawText, formatHint);

        IConfigSnapshot oldSnapshot;
        lock (_gate)
        {
            oldSnapshot = _current;
            _current = newSnapshot;
        }

        Changed?.Invoke(this, new ConfigChangedEventArgs(oldSnapshot, newSnapshot));
    }
}
