namespace Mihira.Core.Models;

public sealed class MihiraSettings
{
    public string? KernelPath { get; set; }
    public string? ActiveConfigPath { get; set; }

    public string Theme { get; set; } = "跟随系统";
    public int BackupKeepCount { get; set; } = 10;
    public int SubscriptionUpdateHours { get; set; } = 12;

    public bool EnableSystemProxy { get; set; }
    public bool EnableAutoStart { get; set; }

    public double? WindowWidth { get; set; }
    public double? WindowHeight { get; set; }
    public double? WindowX { get; set; }
    public double? WindowY { get; set; }

    public string KernelDownloadUrlWindows { get; set; } = "https://example.com/mihomo/windows/mihomo.exe";
    public string KernelDownloadUrlLinux { get; set; } = "https://example.com/mihomo/linux/mihomo";
    public string KernelDownloadUrlMacOS { get; set; } = "https://example.com/mihomo/macos/mihomo";
}

