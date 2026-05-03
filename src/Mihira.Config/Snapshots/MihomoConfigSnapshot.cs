using Mihira.Config.Models.Raw;
using Mihira.Config.Models.Runtime;
using Mihira.Core.Config;

namespace Mihira.Config.Snapshots;

/// <summary>
/// Mihira 配置快照。
/// </summary>
public sealed class MihomoConfigSnapshot : IConfigSnapshot
{
    public required string RawText { get; init; }
    public required string Format { get; init; }
    public required DateTimeOffset LoadedAt { get; init; }
    public required MihomoRawConfig RawConfig { get; init; }
    public required MihomoConfigModel ConfigModel { get; init; }
    public required DeferredConfigPlan DeferredPlan { get; init; }
}
