using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Mihira.Core.Config;

public sealed class MihomoConfigDocument
{
    private readonly Dictionary<object, object?> _root;

    private MihomoConfigDocument(Dictionary<object, object?> root)
    {
        _root = root;
    }

    public static MihomoConfigDocument FromYaml(string yaml)
    {
        var deserializer = new DeserializerBuilder()
            .WithNamingConvention(NullNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();

        var obj = deserializer.Deserialize<object?>(yaml);
        if (obj is null)
            return new MihomoConfigDocument(new Dictionary<object, object?>());

        if (obj is Dictionary<object, object?> dict)
            return new MihomoConfigDocument(dict);

        throw new InvalidOperationException("YAML 顶层结构不是映射对象。");
    }

    public string ToYaml()
    {
        var serializer = new SerializerBuilder()
            .WithNamingConvention(NullNamingConvention.Instance)
            .ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitNull)
            .Build();

        return serializer.Serialize(_root);
    }

    public int? 获取代理端口()
    {
        var v = GetInt("mixed-port") ?? GetInt("port");
        return v;
    }

    public void 设置代理端口(int port)
    {
        Set("mixed-port", port);
        Remove("port");
    }

    public string 获取运行模式()
    {
        return GetString("mode") ?? "rule";
    }

    public void 设置运行模式(string mode)
    {
        Set("mode", mode);
    }

    public string 获取日志级别()
    {
        return GetString("log-level") ?? "info";
    }

    public void 设置日志级别(string level)
    {
        Set("log-level", level);
    }

    public bool 获取DNS启用()
    {
        var dns = GetMap("dns");
        if (dns is null)
            return false;
        if (dns.TryGetValue("enable", out var v) && v is bool b)
            return b;
        if (dns.TryGetValue("enable", out v) && v is string s && bool.TryParse(s, out var parsed))
            return parsed;
        return false;
    }

    public void 设置DNS启用(bool enabled)
    {
        var dns = GetOrCreateMap("dns");
        dns["enable"] = enabled;
    }

    public IReadOnlyDictionary<object, object?> Root => _root;

    private int? GetInt(string key)
    {
        if (!_root.TryGetValue(key, out var v) || v is null)
            return null;
        if (v is int i)
            return i;
        if (v is long l)
            return (int)l;
        if (v is string s && int.TryParse(s, out var parsed))
            return parsed;
        return null;
    }

    private string? GetString(string key)
    {
        if (!_root.TryGetValue(key, out var v) || v is null)
            return null;
        return v.ToString();
    }

    private Dictionary<object, object?>? GetMap(string key)
    {
        if (!_root.TryGetValue(key, out var v) || v is null)
            return null;
        return v as Dictionary<object, object?>;
    }

    private Dictionary<object, object?> GetOrCreateMap(string key)
    {
        var map = GetMap(key);
        if (map is not null)
            return map;
        map = new Dictionary<object, object?>();
        _root[key] = map;
        return map;
    }

    private void Set(string key, object? value)
    {
        _root[key] = value;
    }

    private void Remove(string key)
    {
        _root.Remove(key);
    }
}
