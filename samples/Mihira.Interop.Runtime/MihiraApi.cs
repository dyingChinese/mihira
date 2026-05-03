namespace Mihira.Interop.Runtime;

/// <summary>
/// 供跨语言示例调用的最小 API 外观（Facade）。
/// <para>
/// 说明：该工程仅演示“如何被外部语言加载并调用 .NET 程序集”，不代表最终对外 API 设计。
/// </para>
/// </summary>
public static class MihiraApi
{
    public static string GetVersion() => "0.1.0-dev";

    public static int Add(int a, int b) => a + b;
}

