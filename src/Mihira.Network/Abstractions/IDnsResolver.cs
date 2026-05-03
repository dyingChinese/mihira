namespace Mihira.Network.Abstractions;

/// <summary>
/// DNS 解析器抽象（单例模式：由 Host 生命周期保证单例实例与线程安全）。
/// </summary>
public interface IDnsResolver
{
    ValueTask<IReadOnlyList<DnsAnswer>> ResolveAsync(string host, CancellationToken cancellationToken);
}

public sealed record DnsAnswer(string Address, int Family, int? TtlSeconds);

