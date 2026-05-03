namespace Mihira.Core.Models;

public sealed class SubscriptionItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string 名称 { get; set; } = "新订阅";
    public string 链接 { get; set; } = "";
    public bool 启用 { get; set; } = true;
    public int 排序 { get; set; }
    public DateTimeOffset? 上次更新 { get; set; }
    public string? Provider文件名 { get; set; }
}

