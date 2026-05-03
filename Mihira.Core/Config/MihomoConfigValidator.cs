namespace Mihira.Core.Config;

public static class MihomoConfigValidator
{
    public static (bool Success, string Message) 校验(MihomoConfigDocument doc)
    {
        var port = doc.获取代理端口();
        if (port is null)
            return (false, "代理端口未设置。");
        if (port < 1 || port > 65535)
            return (false, "代理端口范围必须是 1-65535。");

        var mode = (doc.获取运行模式() ?? "").Trim().ToLowerInvariant();
        if (mode is not ("rule" or "global" or "direct"))
            return (false, "运行模式仅支持：规则 / 全局 / 直连。");

        var level = (doc.获取日志级别() ?? "").Trim().ToLowerInvariant();
        if (level is not ("debug" or "info" or "warning" or "error" or "silent"))
            return (false, "日志级别仅支持：debug/info/warning/error/silent。");

        return (true, "配置校验通过。");
    }
}

