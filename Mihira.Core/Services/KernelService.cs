using System.Diagnostics;
using Mihira.Core.Models;
using Mihira.Infrastructure.Abstractions;

namespace Mihira.Core.Services;

public sealed class KernelService
{
    private readonly IAppPaths _paths;
    private readonly IFileSystem _fs;
    private readonly IHttpService _http;
    private readonly IProcessService _process;
    private readonly SettingsService _settings;
    private readonly ConfigService _config;
    private readonly LogService _log;

    private Process? _running;
    private CancellationTokenSource? _readCts;

    public KernelService(
        IAppPaths paths,
        IFileSystem fs,
        IHttpService http,
        IProcessService process,
        SettingsService settings,
        ConfigService config,
        LogService log)
    {
        _paths = paths;
        _fs = fs;
        _http = http;
        _process = process;
        _settings = settings;
        _config = config;
        _log = log;
    }

    public KernelStatus 状态 { get; private set; } = KernelStatus.未安装;
    public string 状态说明 { get; private set; } = "未检测";
    public string? 最近一次启动失败原因 { get; private set; }

    public bool 正在运行 => _running is { HasExited: false };

    public string 获取内核路径()
    {
        var configured = _settings.Current.KernelPath;
        if (!string.IsNullOrWhiteSpace(configured))
            return configured;

        return GetDefaultKernelPath();
    }

    public async Task<(KernelStatus Status, string Message)> RefreshStatusAsync(CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (正在运行)
            {
                状态 = KernelStatus.运行中;
                状态说明 = "运行中";
                return (状态, 状态说明);
            }

            var path = 获取内核路径();
            if (!_fs.FileExists(path))
            {
                状态 = KernelStatus.未安装;
                状态说明 = "未安装";
                return (状态, 状态说明);
            }

            状态 = KernelStatus.已安装未运行;
            状态说明 = "已安装未运行";
            return (状态, 状态说明);
        }
        catch (OperationCanceledException)
        {
            return (状态, "操作已取消。");
        }
        catch (Exception ex)
        {
            状态 = KernelStatus.启动失败;
            状态说明 = $"检测内核状态失败：{ex.Message}";
            return (状态, 状态说明);
        }
    }

    public async Task<(bool Success, string Message)> 下载内核Async(IProgress<double>? progress, CancellationToken cancellationToken)
    {
        try
        {
            _paths.EnsureCreated();
            var url = GetDownloadUrl();
            if (string.IsNullOrWhiteSpace(url) || url.Contains("example.com", StringComparison.OrdinalIgnoreCase))
                return (false, "下载地址是占位符，请在“设置”中替换为真实地址。");

            var dest = GetDefaultKernelPath();
            await _http.DownloadFileAsync(url, dest, progress, cancellationToken).ConfigureAwait(false);

            if (!_fs.FileExists(dest))
                return (false, "下载完成后未找到内核文件。");

            var len = _fs.GetFileLength(dest);
            if (len <= 0)
                return (false, "下载的内核文件为空。");

            if (!OperatingSystem.IsWindows())
            {
                try
                {
                    File.SetUnixFileMode(dest, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
                }
                catch
                {
                }
            }

            _settings.Current.KernelPath = dest;
            await _settings.SaveAsync(cancellationToken).ConfigureAwait(false);

            await RefreshStatusAsync(cancellationToken).ConfigureAwait(false);
            return (true, "内核下载完成。");
        }
        catch (OperationCanceledException)
        {
            return (false, "下载已取消。");
        }
        catch (Exception ex)
        {
            return (false, $"下载内核失败：{ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> 启动Async(CancellationToken cancellationToken)
    {
        try
        {
            最近一次启动失败原因 = null;

            var kernelPath = 获取内核路径();
            if (!_fs.FileExists(kernelPath))
                return (false, "未找到内核文件，请先下载或选择内核路径。");

            var cfgPath = _settings.Current.ActiveConfigPath;
            if (string.IsNullOrWhiteSpace(cfgPath))
            {
                await _config.EnsureDefaultConfigAsync(cancellationToken).ConfigureAwait(false);
                cfgPath = _paths.DefaultConfigFile;
                _settings.Current.ActiveConfigPath = cfgPath;
                await _settings.SaveAsync(cancellationToken).ConfigureAwait(false);
            }

            var load = await _config.LoadAsync(cfgPath, cancellationToken).ConfigureAwait(false);
            if (!load.Success)
                return (false, $"配置校验失败：{load.Message}");

            var psi = new ProcessStartInfo
            {
                FileName = kernelPath,
                Arguments = $"-f \"{cfgPath}\"",
                WorkingDirectory = Path.GetDirectoryName(kernelPath) ?? Environment.CurrentDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            _running = _process.Start(psi);
            _log.Add("内核已启动。");

            _readCts?.Cancel();
            _readCts = new CancellationTokenSource();
            _ = Task.Run(() => PumpAsync(_running, _readCts.Token), _readCts.Token);

            await Task.Delay(500, cancellationToken).ConfigureAwait(false);
            if (_running.HasExited)
            {
                var code = _running.ExitCode;
                状态 = KernelStatus.启动失败;
                最近一次启动失败原因 = $"进程已退出，退出码：{code}";
                状态说明 = "启动失败";
                return (false, $"内核启动失败：{最近一次启动失败原因}");
            }

            状态 = KernelStatus.运行中;
            状态说明 = "运行中";
            return (true, "内核启动成功。");
        }
        catch (OperationCanceledException)
        {
            return (false, "启动已取消。");
        }
        catch (Exception ex)
        {
            状态 = KernelStatus.启动失败;
            状态说明 = "启动失败";
            最近一次启动失败原因 = ex.Message;
            return (false, $"内核启动失败：{ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> 停止Async(CancellationToken cancellationToken)
    {
        try
        {
            if (_running is null || _running.HasExited)
            {
                await RefreshStatusAsync(cancellationToken).ConfigureAwait(false);
                return (true, "内核未在运行。");
            }

            _log.Add("正在停止内核...");

            try
            {
                _running.CloseMainWindow();
            }
            catch
            {
            }

            var exited = await _process.WaitForExitAsync(_running, TimeSpan.FromSeconds(2), cancellationToken).ConfigureAwait(false);
            if (!exited)
            {
                _process.Kill(_running, entireProcessTree: true);
                await _process.WaitForExitAsync(_running, TimeSpan.FromSeconds(2), cancellationToken).ConfigureAwait(false);
            }

            _readCts?.Cancel();
            _running.Dispose();
            _running = null;

            await RefreshStatusAsync(cancellationToken).ConfigureAwait(false);
            _log.Add("内核已停止。");
            return (true, "内核已停止。");
        }
        catch (OperationCanceledException)
        {
            return (false, "停止已取消。");
        }
        catch (Exception ex)
        {
            return (false, $"停止内核失败：{ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> 重启Async(CancellationToken cancellationToken)
    {
        var stop = await 停止Async(cancellationToken).ConfigureAwait(false);
        if (!stop.Success)
            return stop;
        return await 启动Async(cancellationToken).ConfigureAwait(false);
    }

    private async Task PumpAsync(Process process, CancellationToken cancellationToken)
    {
        try
        {
            var stdout = Task.Run(async () =>
            {
                while (!cancellationToken.IsCancellationRequested && !process.HasExited)
                {
                    var line = await process.StandardOutput.ReadLineAsync().ConfigureAwait(false);
                    if (line is null)
                        break;
                    _log.Add(line);
                }
            }, cancellationToken);

            var stderr = Task.Run(async () =>
            {
                while (!cancellationToken.IsCancellationRequested && !process.HasExited)
                {
                    var line = await process.StandardError.ReadLineAsync().ConfigureAwait(false);
                    if (line is null)
                        break;
                    _log.Add($"[错误] {line}");
                }
            }, cancellationToken);

            await Task.WhenAll(stdout, stderr).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log.Add($"日志读取异常：{ex.Message}");
        }
    }

    private string GetDefaultKernelPath()
    {
        var fileName = OperatingSystem.IsWindows() ? "mihomo.exe" : "mihomo";
        return Path.Combine(_paths.KernelsDir, fileName);
    }

    private string GetDownloadUrl()
    {
        if (OperatingSystem.IsWindows())
            return _settings.Current.KernelDownloadUrlWindows;
        if (OperatingSystem.IsMacOS())
            return _settings.Current.KernelDownloadUrlMacOS;
        return _settings.Current.KernelDownloadUrlLinux;
    }
}

