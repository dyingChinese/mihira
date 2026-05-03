using System.Diagnostics;
using Mihira.Infrastructure.Abstractions;

namespace Mihira.Infrastructure.ProcessManagement;

public sealed class DefaultProcessService : IProcessService
{
    public global::System.Diagnostics.Process Start(global::System.Diagnostics.ProcessStartInfo startInfo) => System.Diagnostics.Process.Start(startInfo) ?? throw new InvalidOperationException("进程启动失败。");

    public async Task<bool> WaitForExitAsync(global::System.Diagnostics.Process process, TimeSpan timeout, CancellationToken cancellationToken)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(timeout);
            await process.WaitForExitAsync(cts.Token).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException)
        {
            return process.HasExited;
        }
    }

    public void Kill(global::System.Diagnostics.Process process, bool entireProcessTree)
    {
        if (process.HasExited)
            return;
        process.Kill(entireProcessTree);
    }
}
