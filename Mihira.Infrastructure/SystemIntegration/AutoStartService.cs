using Mihira.Infrastructure.Abstractions;
using Mihira.Infrastructure.Primitives;
using Microsoft.Win32;

namespace Mihira.Infrastructure.SystemIntegration;

public sealed class AutoStartService : IAutoStartService
{
    private const string AppName = "Mihira";

    public bool IsSupported => OperatingSystem.IsWindows();

    public Task<OperationResult> SetEnabledAsync(bool enabled, string appExecutablePath, CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
            return Task.FromResult(OperationResult.Fail("当前系统暂不支持自动配置开机自启。"));

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
            if (key is null)
                return Task.FromResult(OperationResult.Fail("无法打开开机自启设置（注册表项缺失）。"));

            if (enabled)
            {
                var value = $"\"{appExecutablePath}\"";
                key.SetValue(AppName, value, RegistryValueKind.String);
                return Task.FromResult(OperationResult.Ok("已启用开机自启。"));
            }

            key.DeleteValue(AppName, throwOnMissingValue: false);
            return Task.FromResult(OperationResult.Ok("已关闭开机自启。"));
        }
        catch (OperationCanceledException)
        {
            return Task.FromResult(OperationResult.Fail("操作已取消。"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(OperationResult.Fail($"设置开机自启失败：{ex.Message}"));
        }
    }
}

