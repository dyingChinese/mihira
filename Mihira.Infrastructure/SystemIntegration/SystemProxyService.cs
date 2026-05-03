using System.Runtime.InteropServices;
using Mihira.Infrastructure.Abstractions;
using Mihira.Infrastructure.Primitives;
using Microsoft.Win32;

namespace Mihira.Infrastructure.SystemIntegration;

public sealed class SystemProxyService : ISystemProxyService
{
    public bool IsSupported => OperatingSystem.IsWindows();

    public Task<OperationResult> SetEnabledAsync(bool enabled, string proxyServer, CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
            return Task.FromResult(OperationResult.Fail("当前系统暂不支持自动设置系统代理。"));

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings", writable: true);
            if (key is null)
                return Task.FromResult(OperationResult.Fail("无法打开系统代理设置（注册表项缺失）。"));

            key.SetValue("ProxyEnable", enabled ? 1 : 0, RegistryValueKind.DWord);
            if (enabled)
                key.SetValue("ProxyServer", proxyServer, RegistryValueKind.String);
            else
                key.DeleteValue("ProxyServer", throwOnMissingValue: false);

            InternetSetOption(IntPtr.Zero, INTERNET_OPTION_SETTINGS_CHANGED, IntPtr.Zero, 0);
            InternetSetOption(IntPtr.Zero, INTERNET_OPTION_REFRESH, IntPtr.Zero, 0);

            return Task.FromResult(OperationResult.Ok(enabled ? "系统代理已开启。" : "系统代理已关闭。"));
        }
        catch (OperationCanceledException)
        {
            return Task.FromResult(OperationResult.Fail("操作已取消。"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(OperationResult.Fail($"设置系统代理失败：{ex.Message}"));
        }
    }

    private const int INTERNET_OPTION_SETTINGS_CHANGED = 39;
    private const int INTERNET_OPTION_REFRESH = 37;

    [DllImport("wininet.dll", SetLastError = true)]
    private static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);
}

