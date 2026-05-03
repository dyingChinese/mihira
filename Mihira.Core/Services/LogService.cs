using System.Collections.Concurrent;

namespace Mihira.Core.Services;

public sealed class LogService
{
    private readonly ConcurrentQueue<string> _queue = new();
    private readonly int _maxLines;

    public LogService(int maxLines = 5000)
    {
        _maxLines = maxLines;
    }

    public event Action<string>? LineReceived;

    public IReadOnlyList<string> Snapshot()
    {
        return _queue.ToArray();
    }

    public void Clear()
    {
        while (_queue.TryDequeue(out _))
        {
        }
    }

    public void Add(string line)
    {
        var text = $"[{DateTimeOffset.Now:HH:mm:ss}] {line}";
        _queue.Enqueue(text);
        while (_queue.Count > _maxLines && _queue.TryDequeue(out _))
        {
        }
        LineReceived?.Invoke(text);
    }
}

