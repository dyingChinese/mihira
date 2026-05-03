using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Mihira.App.Mvvm;

namespace Mihira.App.Ui;

public partial class MessageBoxWindow : Window
{
    private TaskCompletionSource<bool>? _tcs;

    public MessageBoxWindow()
    {
        AvaloniaXamlLoader.Load(this);
        var ok = this.FindControl<Button>("OkButton");
        var cancel = this.FindControl<Button>("CancelButton");
        ok.Click += (_, _) => CloseWithResult(true);
        cancel.Click += (_, _) => CloseWithResult(false);
    }

    public static async Task ShowAsync(Window owner, string title, string message)
    {
        var w = new MessageBoxWindow();
        w._tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        w.DataContext = new MessageBoxViewModel(title, message, showCancel: false);
        w.Closed += (_, _) => w._tcs.TrySetResult(false);
        await w.ShowDialog(owner);
    }

    public static async Task<bool> ConfirmAsync(Window owner, string title, string message)
    {
        var w = new MessageBoxWindow();
        w._tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        w.DataContext = new MessageBoxViewModel(title, message, showCancel: true);
        w.Closed += (_, _) => w._tcs.TrySetResult(false);
        await w.ShowDialog(owner);
        return await w._tcs.Task.ConfigureAwait(false);
    }

    private void CloseWithResult(bool result)
    {
        _tcs?.TrySetResult(result);
        Close();
    }

    private sealed class MessageBoxViewModel : ObservableObject
    {
        public MessageBoxViewModel(string title, string message, bool showCancel)
        {
            标题 = title;
            内容 = message;
            显示取消 = showCancel;
        }

        public string 标题 { get; }
        public string 内容 { get; }
        public bool 显示取消 { get; }
    }
}
