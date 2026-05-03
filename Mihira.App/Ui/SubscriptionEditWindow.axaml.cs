using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Mihira.App.Mvvm;
using Mihira.Core.Models;

namespace Mihira.App.Ui;

public partial class SubscriptionEditWindow : Window
{
    private TaskCompletionSource<SubscriptionItem?>? _tcs;

    public SubscriptionEditWindow()
    {
        AvaloniaXamlLoader.Load(this);
        this.FindControl<Button>("OkButton").Click += (_, _) => CloseWithResult(true);
        this.FindControl<Button>("CancelButton").Click += (_, _) => CloseWithResult(false);
    }

    public static async Task<SubscriptionItem?> ShowAsync(Window owner, SubscriptionItem? item)
    {
        var window = new SubscriptionEditWindow();
        window._tcs = new TaskCompletionSource<SubscriptionItem?>(TaskCreationOptions.RunContinuationsAsynchronously);
        window.DataContext = new Vm(item);
        window.Closed += (_, _) => window._tcs.TrySetResult(null);
        await window.ShowDialog(owner);
        return await window._tcs.Task.ConfigureAwait(false);
    }

    private void CloseWithResult(bool ok)
    {
        if (_tcs is null)
        {
            Close();
            return;
        }

        if (ok && DataContext is Vm vm)
        {
            if (string.IsNullOrWhiteSpace(vm.链接))
            {
                _tcs.TrySetResult(null);
                Close();
                return;
            }
            _tcs.TrySetResult(vm.ToModel());
        }
        else
        {
            _tcs.TrySetResult(null);
        }
        Close();
    }

    private sealed class Vm : ObservableObject
    {
        private string _名称;
        private string _链接;
        private bool _启用;

        public Vm(SubscriptionItem? item)
        {
            var m = item ?? new SubscriptionItem();
            Id = m.Id;
            _名称 = m.名称;
            _链接 = m.链接;
            _启用 = m.启用;
            标题 = item is null ? "新增订阅" : "编辑订阅";
            排序 = m.排序;
            上次更新 = m.上次更新;
            Provider文件名 = m.Provider文件名;
        }

        public string 标题 { get; }
        public string Id { get; }
        public int 排序 { get; }
        public DateTimeOffset? 上次更新 { get; }
        public string? Provider文件名 { get; }

        public string 名称
        {
            get => _名称;
            set => SetProperty(ref _名称, value);
        }

        public string 链接
        {
            get => _链接;
            set => SetProperty(ref _链接, value);
        }

        public bool 启用
        {
            get => _启用;
            set => SetProperty(ref _启用, value);
        }

        public SubscriptionItem ToModel()
        {
            return new SubscriptionItem
            {
                Id = Id,
                名称 = 名称?.Trim() ?? "",
                链接 = 链接?.Trim() ?? "",
                启用 = 启用,
                排序 = 排序,
                上次更新 = 上次更新,
                Provider文件名 = Provider文件名
            };
        }
    }
}

