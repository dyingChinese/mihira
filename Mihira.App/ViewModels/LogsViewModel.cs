using System.Collections.ObjectModel;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Mihira.App.Mvvm;
using Mihira.App.Ui;
using Mihira.Core;

namespace Mihira.App.ViewModels;

public sealed class LogsViewModel : PageViewModelBase
{
    private readonly AppServices _services;
    private readonly object _gate = new();
    private string _关键字 = "";

    public LogsViewModel(AppServices services)
    {
        _services = services;
        清空命令 = new AsyncRelayCommand(ClearAsync);
        导出命令 = new AsyncRelayCommand(ExportAsync);
        _services.Logs.LineReceived += OnLine;

        foreach (var l in _services.Logs.Snapshot())
            日志列表.Add(l);
        ApplyFilter();
    }

    public override string 标题 => "日志";

    public ObservableCollection<string> 日志列表 { get; } = new();
    public ObservableCollection<string> 过滤后日志列表 { get; } = new();

    public string 关键字
    {
        get => _关键字;
        set
        {
            if (SetProperty(ref _关键字, value))
                ApplyFilter();
        }
    }

    public AsyncRelayCommand 清空命令 { get; }
    public AsyncRelayCommand 导出命令 { get; }

    private void OnLine(string line)
    {
        Dispatcher.UIThread.Post(() =>
        {
            lock (_gate)
            {
                日志列表.Add(line);
                while (日志列表.Count > 5000)
                    日志列表.RemoveAt(0);
            }
            ApplyFilter();
        });
    }

    private void ApplyFilter()
    {
        var keyword = (关键字 ?? "").Trim();
        IEnumerable<string> list = 日志列表;
        if (!string.IsNullOrWhiteSpace(keyword))
            list = list.Where(x => x.Contains(keyword, StringComparison.OrdinalIgnoreCase));

        过滤后日志列表.Clear();
        foreach (var l in list)
            过滤后日志列表.Add(l);
    }

    private async Task ClearAsync(CancellationToken ct)
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            _services.Logs.Clear();
            日志列表.Clear();
            过滤后日志列表.Clear();
        });
    }

    private async Task ExportAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;

        try
        {
            var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "导出日志",
                SuggestedFileName = "mihira.log.txt"
            });

            if (file is null)
                return;

            var text = string.Join(Environment.NewLine, 日志列表);
            await File.WriteAllTextAsync(file.Path.LocalPath, text, ct);
            await MessageBoxWindow.ShowAsync(owner, "提示", "日志已导出。");
        }
        catch (Exception ex)
        {
            await MessageBoxWindow.ShowAsync(owner, "错误", $"导出日志失败：{ex.Message}");
        }
    }
}

