namespace Mihira.Host;

internal sealed class HostControlPlaneBindingCoordinator
{
    private readonly object _gate = new();
    private HostControlPlaneBindingOptions _current;

    public HostControlPlaneBindingCoordinator(HostControlPlaneBindingOptions initial)
    {
        _current = initial;
    }

    public HostControlPlaneBindingOptions Current
    {
        get
        {
            lock (_gate)
            {
                return _current;
            }
        }
    }

    public void Update(HostControlPlaneBindingOptions next)
    {
        lock (_gate)
        {
            _current = next;
        }
    }
}

