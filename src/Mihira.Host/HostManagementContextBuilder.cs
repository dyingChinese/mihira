using Mihira.Core.Modularity;

namespace Mihira.Host;

internal static class HostManagementContextBuilder
{
    public static HostManagementContext Build(
        HostRuntimeDiagnosticsSnapshot diagnosticsSnapshot,
        IReadOnlyList<IModule> modules,
        Func<HostManagementReloadResult>? reloadAction = null,
        HostControlPlaneBindingOptions? controlPlaneBinding = null,
        Func<HostManagementHttpRuntimeRestartResult>? httpRuntimeRestartAction = null,
        Func<string?, int?, HostManagementHttpRuntimeBindingMutationResult>? httpRuntimeBindingMutationAction = null)
    {
        return new HostManagementContext
        {
            DiagnosticsSnapshot = diagnosticsSnapshot,
            Modules = CreateModuleSnapshots(modules),
            ReloadAction = reloadAction,
            ControlPlaneBinding = controlPlaneBinding,
            HttpRuntimeRestartAction = httpRuntimeRestartAction,
            HttpRuntimeBindingMutationAction = httpRuntimeBindingMutationAction,
        };
    }

    public static IReadOnlyList<HostManagedModuleSnapshot> CreateModuleSnapshots(
        IReadOnlyList<IModule> modules,
        HostManagedModulePhase phase = HostManagedModulePhase.Registered)
    {
        return modules
            .Select(module => new HostManagedModuleSnapshot
            {
                Name = module.Name,
                Version = module.Version,
                Phase = phase,
            })
            .ToArray();
    }
}
