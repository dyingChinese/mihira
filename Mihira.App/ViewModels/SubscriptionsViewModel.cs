using System.Collections.ObjectModel;
using Avalonia.Threading;
using Mihira.App.Mvvm;
using Mihira.App.Ui;
using Mihira.Core;
using Mihira.Core.Models;

namespace Mihira.App.ViewModels;

public sealed class SubscriptionsViewModel : PageViewModelBase
{
    private readonly AppServices _services;
    private SubscriptionItem? _selected;
    private string _节点筛选 = "";
    private string _节点提示 = "";

    public SubscriptionsViewModel(AppServices services)
    {
        _services = services;
        刷新命令 = new AsyncRelayCommand(RefreshAsync);
        新增命令 = new AsyncRelayCommand(AddAsync);
        编辑命令 = new AsyncRelayCommand(EditAsync, () => 选中项 is not null);
        删除命令 = new AsyncRelayCommand(DeleteAsync, () => 选中项 is not null);
        上移命令 = new AsyncRelayCommand(MoveUpAsync, () => 选中项 is not null);
        下移命令 = new AsyncRelayCommand(MoveDownAsync, () => 选中项 is not null);
        更新全部命令 = new AsyncRelayCommand(UpdateAllAsync);
        更新选中命令 = new AsyncRelayCommand(UpdateSelectedAsync, () => 选中项 is not null);
        读取节点命令 = new AsyncRelayCommand(LoadNodesAsync, () => 选中项 is not null);

        _ = RefreshAsync(CancellationToken.None);
    }

    public override string 标题 => "订阅";

    public ObservableCollection<SubscriptionItem> 订阅列表 { get; } = new();
    public ObservableCollection<string> 节点列表 { get; } = new();
    public ObservableCollection<string> 过滤后节点列表 { get; } = new();

    public SubscriptionItem? 选中项
    {
        get => _selected;
        set
        {
            if (SetProperty(ref _selected, value))
            {
                编辑命令.RaiseCanExecuteChanged();
                删除命令.RaiseCanExecuteChanged();
                上移命令.RaiseCanExecuteChanged();
                下移命令.RaiseCanExecuteChanged();
                更新选中命令.RaiseCanExecuteChanged();
                读取节点命令.RaiseCanExecuteChanged();
            }
        }
    }

    public string 节点筛选
    {
        get => _节点筛选;
        set
        {
            if (SetProperty(ref _节点筛选, value))
                ApplyNodeFilter();
        }
    }

    public string 节点提示
    {
        get => _节点提示;
        private set => SetProperty(ref _节点提示, value);
    }

    public AsyncRelayCommand 刷新命令 { get; }
    public AsyncRelayCommand 新增命令 { get; }
    public AsyncRelayCommand 编辑命令 { get; }
    public AsyncRelayCommand 删除命令 { get; }
    public AsyncRelayCommand 上移命令 { get; }
    public AsyncRelayCommand 下移命令 { get; }
    public AsyncRelayCommand 更新全部命令 { get; }
    public AsyncRelayCommand 更新选中命令 { get; }
    public AsyncRelayCommand 读取节点命令 { get; }

    private async Task RefreshAsync(CancellationToken ct)
    {
        await _services.Subscriptions.LoadAsync(ct).ConfigureAwait(false);
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            订阅列表.Clear();
            foreach (var i in _services.Subscriptions.Items.OrderBy(x => x.排序))
                订阅列表.Add(i);
        });
    }

    private async Task AddAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;

        var item = await SubscriptionEditWindow.ShowAsync(owner, null);
        if (item is null)
            return;

        _services.Subscriptions.Items.Add(item);
        _services.Subscriptions.NormalizeOrder();
        await _services.Subscriptions.SaveAsync(ct).ConfigureAwait(false);
        await RefreshAsync(ct).ConfigureAwait(false);
    }

    private async Task EditAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null || 选中项 is null)
            return;

        var edited = await SubscriptionEditWindow.ShowAsync(owner, 选中项);
        if (edited is null)
            return;

        var idx = _services.Subscriptions.Items.FindIndex(x => x.Id == edited.Id);
        if (idx >= 0)
            _services.Subscriptions.Items[idx] = edited;
        _services.Subscriptions.NormalizeOrder();
        await _services.Subscriptions.SaveAsync(ct).ConfigureAwait(false);
        await RefreshAsync(ct).ConfigureAwait(false);
    }

    private async Task DeleteAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null || 选中项 is null)
            return;

        var ok = await MessageBoxWindow.ConfirmAsync(owner, "确认", $"确定要删除订阅“{选中项.名称}”吗？");
        if (!ok)
            return;

        _services.Subscriptions.Items.RemoveAll(x => x.Id == 选中项.Id);
        _services.Subscriptions.NormalizeOrder();
        await _services.Subscriptions.SaveAsync(ct).ConfigureAwait(false);
        await RefreshAsync(ct).ConfigureAwait(false);
    }

    private async Task MoveUpAsync(CancellationToken ct)
    {
        if (选中项 is null)
            return;
        var idx = _services.Subscriptions.Items.FindIndex(x => x.Id == 选中项.Id);
        if (idx <= 0)
            return;
        (_services.Subscriptions.Items[idx - 1], _services.Subscriptions.Items[idx]) = (_services.Subscriptions.Items[idx], _services.Subscriptions.Items[idx - 1]);
        _services.Subscriptions.NormalizeOrder();
        await _services.Subscriptions.SaveAsync(ct).ConfigureAwait(false);
        await RefreshAsync(ct).ConfigureAwait(false);
        选中项 = 订阅列表.FirstOrDefault(x => x.Id == _services.Subscriptions.Items[idx - 1].Id);
    }

    private async Task MoveDownAsync(CancellationToken ct)
    {
        if (选中项 is null)
            return;
        var idx = _services.Subscriptions.Items.FindIndex(x => x.Id == 选中项.Id);
        if (idx < 0 || idx >= _services.Subscriptions.Items.Count - 1)
            return;
        (_services.Subscriptions.Items[idx + 1], _services.Subscriptions.Items[idx]) = (_services.Subscriptions.Items[idx], _services.Subscriptions.Items[idx + 1]);
        _services.Subscriptions.NormalizeOrder();
        await _services.Subscriptions.SaveAsync(ct).ConfigureAwait(false);
        await RefreshAsync(ct).ConfigureAwait(false);
        选中项 = 订阅列表.FirstOrDefault(x => x.Id == _services.Subscriptions.Items[idx + 1].Id);
    }

    private async Task UpdateAllAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;
        var r = await _services.SubscriptionUpdate.更新全部Async(ct).ConfigureAwait(false);
        await MessageBoxWindow.ShowAsync(owner, r.Success ? "提示" : "错误", r.Message);
        await RefreshAsync(ct).ConfigureAwait(false);
    }

    private async Task UpdateSelectedAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null || 选中项 is null)
            return;
        var r = await _services.SubscriptionUpdate.更新单个Async(选中项, ct).ConfigureAwait(false);
        await _services.Subscriptions.SaveAsync(ct).ConfigureAwait(false);
        await MessageBoxWindow.ShowAsync(owner, r.Success ? "提示" : "错误", r.Message);
        await RefreshAsync(ct).ConfigureAwait(false);
    }

    private async Task LoadNodesAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null || 选中项 is null)
            return;

        var r = await _services.SubscriptionUpdate.读取节点Async(选中项, ct).ConfigureAwait(false);
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            节点列表.Clear();
            foreach (var n in r.Nodes)
                节点列表.Add(n);
            节点提示 = r.Message;
            ApplyNodeFilter();
        });
        if (!r.Success)
            await MessageBoxWindow.ShowAsync(owner, "提示", r.Message);
    }

    private void ApplyNodeFilter()
    {
        var keyword = (节点筛选 ?? "").Trim();
        var list = string.IsNullOrWhiteSpace(keyword)
            ? 节点列表.ToList()
            : 节点列表.Where(x => x.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList();

        过滤后节点列表.Clear();
        foreach (var n in list)
            过滤后节点列表.Add(n);
    }
}

