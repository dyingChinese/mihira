namespace Mihira.IntegrationTests;

public sealed class HostRuntimeHealthTests
{
    [Xunit.Fact]
    public void Health_Should_Be_Healthy_And_Ready_When_Running()
    {
        var health = Mihira.Host.HostRuntimeDiagnostics.CreateHealth(
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Running,
                Generation = 1,
                UpdatedAt = DateTimeOffset.UtcNow,
                Reason = "host-running",
                Summary = CreateSummary(),
            });

        Assert.Equal(Mihira.Host.HostRuntimeHealthLevel.Healthy, health.Level);
        Assert.True(health.IsHealthy);
        Assert.True(health.IsReady);
    }

    [Xunit.Fact]
    public void Health_Should_Be_Degraded_When_Switching()
    {
        var health = Mihira.Host.HostRuntimeDiagnostics.CreateHealth(
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Switching,
                Generation = 2,
                UpdatedAt = DateTimeOffset.UtcNow,
                Reason = "config-reload",
                Summary = CreateSummary(),
            });

        Assert.Equal(Mihira.Host.HostRuntimeHealthLevel.Degraded, health.Level);
        Assert.True(health.IsHealthy);
        Assert.False(health.IsReady);
    }

    [Xunit.Fact]
    public void Health_Should_Be_Unhealthy_When_Faulted()
    {
        var health = Mihira.Host.HostRuntimeDiagnostics.CreateHealth(
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Faulted,
                Generation = 3,
                UpdatedAt = DateTimeOffset.UtcNow,
                Reason = "unhandled-exception",
                Summary = CreateSummary(),
            });

        Assert.Equal(Mihira.Host.HostRuntimeHealthLevel.Unhealthy, health.Level);
        Assert.False(health.IsHealthy);
        Assert.False(health.IsReady);
    }

    [Xunit.Fact]
    public void Health_Should_Convert_To_Log_Fields()
    {
        var fields = Mihira.Host.HostRuntimeDiagnostics.ToLogFields(
            new Mihira.Host.HostRuntimeHealthSnapshot
            {
                Level = Mihira.Host.HostRuntimeHealthLevel.Degraded,
                IsHealthy = true,
                IsReady = false,
                Phase = Mihira.Host.HostRuntimePhase.Switching,
                Generation = 4,
                UpdatedAt = DateTimeOffset.Parse("2026-05-01T08:10:00+08:00"),
                Reason = "config-reload",
            });

        Assert.Equal("Degraded", fields["healthLevel"]);
        Assert.Equal(true, fields["isHealthy"]);
        Assert.Equal(false, fields["isReady"]);
        Assert.Equal("Switching", fields["runtimePhase"]);
        Assert.Equal(4L, fields["runtimeGeneration"]);
        Assert.Equal("config-reload", fields["healthReason"]);
    }

    [Xunit.Fact]
    public void Health_Should_Be_Degraded_When_Http_Runtime_Is_Starting()
    {
        var health = Mihira.Host.HostRuntimeDiagnostics.CreateHealth(
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Running,
                Generation = 5,
                UpdatedAt = DateTimeOffset.UtcNow,
                Reason = "host-running",
                Summary = CreateSummary(),
            },
            new Mihira.Host.HostHttpRuntimeStatusSnapshot
            {
                Phase = Mihira.Host.HostHttpRuntimePhase.Starting,
                AcceptorName = "http-listener:http://127.0.0.1:9090/",
                ListenerName = "127.0.0.1:9090",
                LastError = null,
                IsDraining = false,
                RestartCount = 0,
                LastRestartAttemptedAt = null,
                LastRestartCompletedAt = null,
                LastRestartSucceeded = null,
                LastRestartMessage = null,
                LastBindingMutationAttemptedAt = null,
                LastBindingMutationCompletedAt = null,
                LastBindingMutationSucceeded = null,
                LastBindingMutationRolledBack = false,
                LastBindingMutationMessage = null,
            });

        Assert.Equal(Mihira.Host.HostRuntimeHealthLevel.Degraded, health.Level);
        Assert.True(health.IsHealthy);
        Assert.False(health.IsReady);
        Assert.Contains("http-runtime-starting", health.Reason);
    }

    [Xunit.Fact]
    public void Health_Should_Be_Degraded_When_Http_Runtime_Is_Draining()
    {
        var health = Mihira.Host.HostRuntimeDiagnostics.CreateHealth(
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Running,
                Generation = 6,
                UpdatedAt = DateTimeOffset.UtcNow,
                Reason = "host-running",
                Summary = CreateSummary(),
            },
            new Mihira.Host.HostHttpRuntimeStatusSnapshot
            {
                Phase = Mihira.Host.HostHttpRuntimePhase.Running,
                AcceptorName = "http-listener:http://127.0.0.1:9090/",
                ListenerName = "127.0.0.1:9090",
                LastError = null,
                IsDraining = true,
                RestartCount = 0,
                LastRestartAttemptedAt = null,
                LastRestartCompletedAt = null,
                LastRestartSucceeded = null,
                LastRestartMessage = null,
                LastBindingMutationAttemptedAt = null,
                LastBindingMutationCompletedAt = null,
                LastBindingMutationSucceeded = null,
                LastBindingMutationRolledBack = false,
                LastBindingMutationMessage = null,
            });

        Assert.Equal(Mihira.Host.HostRuntimeHealthLevel.Degraded, health.Level);
        Assert.True(health.IsHealthy);
        Assert.False(health.IsReady);
        Assert.Contains("http-runtime-draining", health.Reason);
    }

    [Xunit.Fact]
    public void Health_Should_Be_Degraded_When_Http_Runtime_Is_Restarting()
    {
        var health = Mihira.Host.HostRuntimeDiagnostics.CreateHealth(
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Running,
                Generation = 6,
                UpdatedAt = DateTimeOffset.UtcNow,
                Reason = "host-running",
                Summary = CreateSummary(),
            },
            new Mihira.Host.HostHttpRuntimeStatusSnapshot
            {
                Phase = Mihira.Host.HostHttpRuntimePhase.Restarting,
                AcceptorName = "http-listener:http://127.0.0.1:9090/",
                ListenerName = "127.0.0.1:9090",
                LastError = null,
                IsDraining = true,
                RestartCount = 1,
                LastRestartAttemptedAt = DateTimeOffset.UtcNow,
                LastRestartCompletedAt = null,
                LastRestartSucceeded = null,
                LastRestartMessage = "HTTP runtime restart requested.",
                LastBindingMutationAttemptedAt = null,
                LastBindingMutationCompletedAt = null,
                LastBindingMutationSucceeded = null,
                LastBindingMutationRolledBack = false,
                LastBindingMutationMessage = null,
            });

        Assert.Equal(Mihira.Host.HostRuntimeHealthLevel.Degraded, health.Level);
        Assert.True(health.IsHealthy);
        Assert.False(health.IsReady);
        Assert.Contains("http-runtime-restarting", health.Reason);
    }

    [Xunit.Fact]
    public void Health_Should_Describe_Binding_Update_When_Http_Runtime_Is_Restarting_For_Mutation()
    {
        var now = DateTimeOffset.UtcNow;
        var health = Mihira.Host.HostRuntimeDiagnostics.CreateHealth(
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Running,
                Generation = 6,
                UpdatedAt = now,
                Reason = "host-running",
                Summary = CreateSummary(),
            },
            new Mihira.Host.HostHttpRuntimeStatusSnapshot
            {
                Phase = Mihira.Host.HostHttpRuntimePhase.Restarting,
                AcceptorName = "http-listener:http://127.0.0.1:9090/",
                ListenerName = "127.0.0.1:9090",
                LastError = null,
                IsDraining = true,
                RestartCount = 1,
                LastRestartAttemptedAt = now,
                LastRestartCompletedAt = null,
                LastRestartSucceeded = null,
                LastRestartMessage = "HTTP runtime restart requested.",
                LastBindingMutationAttemptedAt = now,
                LastBindingMutationCompletedAt = null,
                LastBindingMutationSucceeded = null,
                LastBindingMutationRolledBack = false,
                LastBindingMutationMessage = "HTTP runtime binding update requested.",
            });

        Assert.Equal(Mihira.Host.HostRuntimeHealthLevel.Degraded, health.Level);
        Assert.True(health.IsHealthy);
        Assert.False(health.IsReady);
        Assert.Contains("http-runtime-binding-updating", health.Reason);
    }

    [Xunit.Fact]
    public void Health_Should_Be_Unhealthy_When_Http_Runtime_Is_Faulted()
    {
        var health = Mihira.Host.HostRuntimeDiagnostics.CreateHealth(
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Running,
                Generation = 7,
                UpdatedAt = DateTimeOffset.UtcNow,
                Reason = "host-running",
                Summary = CreateSummary(),
            },
            new Mihira.Host.HostHttpRuntimeStatusSnapshot
            {
                Phase = Mihira.Host.HostHttpRuntimePhase.Faulted,
                AcceptorName = "http-listener:http://127.0.0.1:9090/",
                ListenerName = "127.0.0.1:9090",
                LastError = "accept-failed: boom",
                IsDraining = false,
                RestartCount = 0,
                LastRestartAttemptedAt = null,
                LastRestartCompletedAt = null,
                LastRestartSucceeded = null,
                LastRestartMessage = null,
                LastBindingMutationAttemptedAt = null,
                LastBindingMutationCompletedAt = null,
                LastBindingMutationSucceeded = null,
                LastBindingMutationRolledBack = false,
                LastBindingMutationMessage = null,
            });

        Assert.Equal(Mihira.Host.HostRuntimeHealthLevel.Unhealthy, health.Level);
        Assert.False(health.IsHealthy);
        Assert.False(health.IsReady);
        Assert.Contains("accept-failed: boom", health.Reason);
    }

    [Xunit.Fact]
    public void Health_Should_Prefer_Binding_Mutation_Failure_Reason_When_Rolled_Back()
    {
        var health = Mihira.Host.HostRuntimeDiagnostics.CreateHealth(
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Running,
                Generation = 8,
                UpdatedAt = DateTimeOffset.UtcNow,
                Reason = "host-running",
                Summary = CreateSummary(),
            },
            new Mihira.Host.HostHttpRuntimeStatusSnapshot
            {
                Phase = Mihira.Host.HostHttpRuntimePhase.Faulted,
                AcceptorName = "http-listener:http://127.0.0.1:9090/",
                ListenerName = "127.0.0.1:9090",
                LastError = "restart-failed: start failed",
                IsDraining = false,
                RestartCount = 1,
                LastRestartAttemptedAt = DateTimeOffset.UtcNow,
                LastRestartCompletedAt = DateTimeOffset.UtcNow,
                LastRestartSucceeded = false,
                LastRestartMessage = "HTTP runtime restart failed: start failed",
                LastBindingMutationAttemptedAt = DateTimeOffset.UtcNow,
                LastBindingMutationCompletedAt = DateTimeOffset.UtcNow,
                LastBindingMutationSucceeded = false,
                LastBindingMutationRolledBack = true,
                LastBindingMutationMessage = "HTTP runtime binding update failed: HTTP runtime restart failed: start failed",
            });

        Assert.Equal(Mihira.Host.HostRuntimeHealthLevel.Unhealthy, health.Level);
        Assert.False(health.IsHealthy);
        Assert.False(health.IsReady);
        Assert.Contains("binding update failed", health.Reason);
    }

    [Xunit.Fact]
    public void Health_Should_Remain_Healthy_When_Binding_Update_Validation_Fails_But_Runtime_Is_Still_Running()
    {
        var health = Mihira.Host.HostRuntimeDiagnostics.CreateHealth(
            new Mihira.Host.HostRuntimeStateSnapshot
            {
                Phase = Mihira.Host.HostRuntimePhase.Running,
                Generation = 9,
                UpdatedAt = DateTimeOffset.UtcNow,
                Reason = "host-running",
                Summary = CreateSummary(),
            },
            new Mihira.Host.HostHttpRuntimeStatusSnapshot
            {
                Phase = Mihira.Host.HostHttpRuntimePhase.Running,
                AcceptorName = "http-listener:http://127.0.0.1:9090/",
                ListenerName = "127.0.0.1:9090",
                LastError = null,
                IsDraining = false,
                RestartCount = 0,
                LastRestartAttemptedAt = null,
                LastRestartCompletedAt = null,
                LastRestartSucceeded = null,
                LastRestartMessage = null,
                LastBindingMutationAttemptedAt = DateTimeOffset.UtcNow,
                LastBindingMutationCompletedAt = DateTimeOffset.UtcNow,
                LastBindingMutationSucceeded = false,
                LastBindingMutationRolledBack = false,
                LastBindingMutationMessage = "Control-plane HTTP binding requires a valid port in range 1-65535.",
            });

        Assert.Equal(Mihira.Host.HostRuntimeHealthLevel.Healthy, health.Level);
        Assert.True(health.IsHealthy);
        Assert.True(health.IsReady);
        Assert.Equal("host-running", health.Reason);
    }

    private static Mihira.Host.HostRuntimeSummary CreateSummary()
        => new()
        {
            IsConfigDriven = true,
            RuleTopLevelCount = 1,
            RuleSubRuleSetCount = 0,
            ProtocolOutboundCount = 1,
            ProtocolGroupCount = 0,
            ListenerCount = 1,
            RuleEngineType = "DefaultRuleEngine",
            DispatcherType = "RuleDrivenNetworkDispatcher",
            ProtocolFactoryType = "DefaultProtocolFactory",
            GroupSelectorType = "DefaultProtocolGroupSelector",
            ForwarderType = "BidirectionalStreamForwarder",
            EventSinkType = "LoggerRuntimeEventSink",
        };
}
