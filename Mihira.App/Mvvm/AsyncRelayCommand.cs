using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Mihira.App.Mvvm;

public sealed class AsyncRelayCommand : ICommand
{
    private readonly Func<CancellationToken, Task> _execute;
    private readonly Func<bool>? _canExecute;
    private CancellationTokenSource? _cts;
    private bool _isRunning;

    public AsyncRelayCommand(Func<CancellationToken, Task> execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (_isRunning == value)
                return;
            _isRunning = value;
            RaiseCanExecuteChanged();
        }
    }

    public bool CanExecute(object? parameter) => !IsRunning && (_canExecute?.Invoke() ?? true);

    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
            return;

        IsRunning = true;
        _cts = new CancellationTokenSource();
        try
        {
            await _execute(_cts.Token).ConfigureAwait(false);
        }
        catch
        {
        }
        finally
        {
            try { _cts.Dispose(); } catch { }
            _cts = null;
            IsRunning = false;
        }
    }

    public void Cancel()
    {
        try { _cts?.Cancel(); } catch { }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

