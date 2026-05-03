using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Mihira.App.Mvvm;
using Mihira.App.Ui;
using Mihira.Core;
using Mihira.Core.Config;

namespace Mihira.App.ViewModels;

public sealed class ConfigViewModel : PageViewModelBase
{
    private readonly AppServices _services;
    private MihomoConfigDocument? _doc;

    private string _配置路径 = "";
    private int _代理端口 = 7890;
    private string _运行模式 = "规则";
    private string _日志级别 = "info";
    private bool _dns启用;

    public ConfigViewModel(AppServices services)
    {
        _services = services;
        刷新命令 = new AsyncRelayCommand(LoadAsync);
        保存命令 = new AsyncRelayCommand(SaveAsync);
        导入命令 = new AsyncRelayCommand(ImportAsync);
        导出命令 = new AsyncRelayCommand(ExportAsync);
        还原备份命令 = new AsyncRelayCommand(RestoreBackupAsync);
        _ = LoadAsync(CancellationToken.None);
    }

    public override string 标题 => "配置";

    public string 配置路径
    {
        get => _配置路径;
        private set => SetProperty(ref _配置路径, value);
    }

    public int 代理端口
    {
        get => _代理端口;
        set => SetProperty(ref _代理端口, value);
    }

    public string 运行模式
    {
        get => _运行模式;
        set => SetProperty(ref _运行模式, value);
    }

    public string 日志级别
    {
        get => _日志级别;
        set => SetProperty(ref _日志级别, value);
    }

    public bool DNS启用
    {
        get => _dns启用;
        set => SetProperty(ref _dns启用, value);
    }

    public IReadOnlyList<string> 运行模式列表 { get; } = new[] { "规则", "全局", "直连" };
    public IReadOnlyList<string> 日志级别列表 { get; } = new[] { "debug", "info", "warning", "error", "silent" };

    public AsyncRelayCommand 刷新命令 { get; }
    public AsyncRelayCommand 保存命令 { get; }
    public AsyncRelayCommand 导入命令 { get; }
    public AsyncRelayCommand 导出命令 { get; }
    public AsyncRelayCommand 还原备份命令 { get; }

    private async Task LoadAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        try
        {
            await _services.Config.EnsureDefaultConfigAsync(ct).ConfigureAwait(false);

            var cfgPath = _services.Settings.Current.ActiveConfigPath;
            if (string.IsNullOrWhiteSpace(cfgPath))
            {
                cfgPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mihira", "config.yaml");
                _services.Settings.Current.ActiveConfigPath = cfgPath;
                await _services.Settings.SaveAsync(ct).ConfigureAwait(false);
            }

            var load = await _services.Config.LoadAsync(cfgPath, ct).ConfigureAwait(false);
            _doc = load.Doc;
            if (!load.Success && owner is not null)
                await MessageBoxWindow.ShowAsync(owner, "提示", load.Message);

            if (_doc is not null)
            {
                var port = _doc.获取代理端口() ?? 7890;
                var mode = _doc.获取运行模式();
                var level = _doc.获取日志级别();
                var dns = _doc.获取DNS启用();

                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    配置路径 = cfgPath;
                    代理端口 = port;
                    运行模式 = mode switch
                    {
                        "global" => "全局",
                        "direct" => "直连",
                        _ => "规则"
                    };
                    日志级别 = level;
                    DNS启用 = dns;
                });
            }
            else
            {
                await Dispatcher.UIThread.InvokeAsync(() => 配置路径 = cfgPath);
            }
        }
        catch (Exception ex)
        {
            if (owner is not null)
                await MessageBoxWindow.ShowAsync(owner, "错误", $"加载配置失败：{ex.Message}");
        }
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;

        try
        {
            _doc ??= MihomoConfigDocument.FromYaml("mixed-port: 7890\nmode: rule\nlog-level: info\n");
            _doc.设置代理端口(代理端口);
            _doc.设置运行模式(运行模式 switch
            {
                "全局" => "global",
                "直连" => "direct",
                _ => "rule"
            });
            _doc.设置日志级别(日志级别);
            _doc.设置DNS启用(DNS启用);

            var backupKeep = _services.Settings.Current.BackupKeepCount;
            var r = await _services.Config.SaveAsync(配置路径, _doc, backupKeep, ct).ConfigureAwait(false);
            await MessageBoxWindow.ShowAsync(owner, r.Success ? "提示" : "错误", r.Message);
        }
        catch (Exception ex)
        {
            await MessageBoxWindow.ShowAsync(owner, "错误", $"保存配置失败：{ex.Message}");
        }
    }

    private async Task ImportAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;

        try
        {
            var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "导入配置文件",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("YAML 文件") { Patterns = new[] { "*.yaml", "*.yml" } }
                }
            });

            var file = files.FirstOrDefault();
            if (file is null)
                return;

            var srcPath = file.Path.LocalPath;
            _services.Settings.Current.ActiveConfigPath = srcPath;
            await _services.Settings.SaveAsync(ct).ConfigureAwait(false);
            await LoadAsync(ct).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await MessageBoxWindow.ShowAsync(owner, "错误", $"导入配置失败：{ex.Message}");
        }
    }

    private async Task ExportAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;

        try
        {
            _doc ??= MihomoConfigDocument.FromYaml("mixed-port: 7890\nmode: rule\nlog-level: info\n");
            var yaml = _doc.ToYaml();

            var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "导出配置文件",
                SuggestedFileName = "config.yaml",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("YAML 文件") { Patterns = new[] { "*.yaml", "*.yml" } }
                }
            });

            if (file is null)
                return;

            await File.WriteAllTextAsync(file.Path.LocalPath, yaml, ct);
            await MessageBoxWindow.ShowAsync(owner, "提示", "配置已导出。");
        }
        catch (Exception ex)
        {
            await MessageBoxWindow.ShowAsync(owner, "错误", $"导出配置失败：{ex.Message}");
        }
    }

    private async Task RestoreBackupAsync(CancellationToken ct)
    {
        var owner = AppWindowLocator.GetMainWindow();
        if (owner is null)
            return;

        try
        {
            var confirm = await MessageBoxWindow.ConfirmAsync(owner, "确认", "确定要还原最近一次备份吗？当前配置将被覆盖。");
            if (!confirm)
                return;

            var r = await _services.Config.RestoreLatestBackupAsync(配置路径, ct).ConfigureAwait(false);
            await MessageBoxWindow.ShowAsync(owner, r.Success ? "提示" : "错误", r.Message);
            await LoadAsync(ct).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await MessageBoxWindow.ShowAsync(owner, "错误", $"还原备份失败：{ex.Message}");
        }
    }
}
