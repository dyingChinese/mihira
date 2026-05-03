namespace Mihira.Infrastructure.Abstractions;

public interface IProcessService
{
    global::System.Diagnostics.Process Start(global::System.Diagnostics.ProcessStartInfo startInfo);
    Task<bool> WaitForExitAsync(global::System.Diagnostics.Process process, TimeSpan timeout, CancellationToken cancellationToken);
    void Kill(global::System.Diagnostics.Process process, bool entireProcessTree);
}
