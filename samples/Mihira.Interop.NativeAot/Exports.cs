using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Mihira.Interop.NativeAot;

public static class Exports
{
    // 说明：
    // - 此处演示 NativeAOT + UnmanagedCallersOnly 导出 C ABI；
    // - 真正工程中应为每个对外 API 定义稳定 ABI（包括：结构体布局、字符串编码、错误码规范、线程模型）。

    [UnmanagedCallersOnly(EntryPoint = "mihira_add")]
    public static int Add(int a, int b) => a + b;

    [UnmanagedCallersOnly(EntryPoint = "mihira_version")]
    public static IntPtr GetVersionUtf8()
    {
        // 返回 UTF-8 NUL 结尾字符串指针（示例：使用进程常驻的静态内存）。
        // 注意：实际工程需要提供释放函数或约定由调用方拷贝。
        return Utf8StringMarshaller.ConvertToUnmanaged("0.1.0-dev");
    }

    private static class Utf8StringMarshaller
    {
        private static IntPtr? _cached;

        public static IntPtr ConvertToUnmanaged(string value)
        {
            if (_cached is not null) return _cached.Value;

            var bytes = System.Text.Encoding.UTF8.GetBytes(value + "\0");
            var mem = Marshal.AllocHGlobal(bytes.Length);
            Marshal.Copy(bytes, 0, mem, bytes.Length);
            _cached = mem;
            return mem;
        }
    }
}

