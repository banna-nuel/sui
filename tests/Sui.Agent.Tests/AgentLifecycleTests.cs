using Sui.Agent.Lifecycle;
using Sui.Agent.Tests.TestSupport;
using Sui.Shared.Devices;

namespace Sui.Agent.Tests;

/// <summary>
/// La máquina de estados con API, hub y reloj falsos. Las esperas avanzan solo cuando la prueba
/// las suelta, así cada paso es determinista.
/// </summary>
public class AgentLifecycleTests
{
    [Fact]
    public async Task FirstRun_Registers_OpensThePageOnce_PollsWithGrowingDelays_AndGoesOnline()
    {
        await using var agent = new LifecycleHarness();
        agent.Start();

        var delays = new List<double>
        {
            (await agent.Delay.ReleaseNextAsync()).TotalSeconds,
            (await agent.Delay.ReleaseNextAsync()).TotalSeconds,
            (await agent.Delay.ReleaseNextAsync()).TotalSeconds,
            (await agent.Delay.ReleaseNextAsync(() => agent.Api.Claimed = true)).TotalSeconds,
        };
        await agent.WaitForPhaseAsync(AgentPhase.Online);

        Assert.Equal([2, 3, 5, 8], delays);
        Assert.Equal(1, agent.Api.Registrations);
        Assert.Single(agent.Opener.Opened);
        Assert.True(agent.Opener.Cleared > 0);
        Assert.NotNull(agent.Store.Load());
        Assert.Equal(
            [AgentPhase.Unregistered, AgentPhase.WaitingClaim, AgentPhase.Claimed, AgentPhase.Online],
            agent.History);
        Assert.Contains(agent.Logger.Messages, m => m.Contains("quedó vinculado a tu cuenta"));
    }

    [Fact]
    public async Task ExpiredClaimToken_IsRenewed_AndThePageReopens_UpToTheHourlyLimit()
    {
        await using var agent = new LifecycleHarness(maxBrowserOpensPerHour: 2);
        agent.Start();

        await agent.Delay.ReleaseNextAsync(() => agent.Time.Advance(TimeSpan.FromMinutes(10)));
        await agent.Delay.ReleaseNextAsync(() => agent.Time.Advance(TimeSpan.FromMinutes(10)));
        var limitWait = await agent.Delay.ReleaseNextAsync();
        await agent.WaitForAsync(() => agent.Opener.Opened.Count == 3, "tercera apertura");

        Assert.Equal(TimeSpan.FromMinutes(40) - TimeSpan.FromSeconds(4), limitWait);
        Assert.Equal(2, agent.Api.Renewals);
        Assert.Equal(3, agent.Opener.Opened.Distinct().Count());
        Assert.Equal(1, agent.Api.Registrations);
    }

    [Fact]
    public async Task RestartWhileUnclaimed_RenewsTheClaimToken_WithoutRegisteringAgain()
    {
        await using var agent = new LifecycleHarness();
        agent.Store.Save(agent.Api.ExistingDevice(claimed: false));
        agent.Start();

        await agent.WaitForAsync(() => agent.Opener.Opened.Count == 1, "página abierta");

        Assert.Equal(0, agent.Api.Registrations);
        Assert.Equal(1, agent.Api.Renewals);
        Assert.Equal(AgentPhase.WaitingClaim, agent.Lifecycle.Phase);
    }

    [Fact]
    public async Task CredentialsNoLongerValid_DeleteTheState_AndTheAgentRegistersAgain()
    {
        await using var agent = new LifecycleHarness();
        var old = agent.Api.ExistingDevice(claimed: true);
        agent.Store.Save(old);
        agent.Api.Revoked = true;
        agent.Start();

        await agent.WaitForAsync(() => agent.Opener.Opened.Count == 1, "página abierta tras registrarse");

        Assert.Equal(1, agent.Api.Registrations);
        Assert.Contains(AgentPhase.Removed, agent.History);
        Assert.NotEqual(old.DeviceId, agent.Store.Load()!.DeviceId);
    }

    [Fact]
    public async Task LostConnection_ReconnectsWithGrowingDelays_LogsPause_AndRemovalStartsOver()
    {
        await using var agent = new LifecycleHarness();
        agent.Store.Save(agent.Api.ExistingDevice(claimed: true));
        agent.Start();
        await agent.WaitForPhaseAsync(AgentPhase.Online);

        agent.Channels.Current!.SimulateClosed();
        var first = await agent.Delay.ReleaseNextAsync(() => agent.Channels.Accept = false);
        var second = await agent.Delay.ReleaseNextAsync(() => agent.Channels.Accept = true);
        await agent.WaitForPhaseAsync(AgentPhase.Online);

        Assert.Equal(TimeSpan.FromSeconds(1), first);
        Assert.Equal(TimeSpan.FromSeconds(2), second);
        Assert.Equal(3, agent.Channels.Created);

        agent.Channels.Current!.SimulateStatus(DeviceStatus.Paused);
        agent.Channels.Current!.SimulateStatus(DeviceStatus.Active);
        Assert.Contains(agent.Logger.Messages, m => m.Contains("Agente en pausa"));
        Assert.Contains(agent.Logger.Messages, m => m.Contains("Agente reanudado"));

        agent.Api.Revoked = true;
        agent.Channels.Current!.SimulateRemoved();
        await agent.WaitForAsync(() => agent.Opener.Opened.Count == 1, "registro nuevo tras desvincular");

        Assert.Equal(1, agent.Api.Registrations);
        Assert.Equal(agent.Channels.Created, agent.Channels.Disposed);
    }

    [Fact]
    public async Task Stopping_ClosesTheHubConnection()
    {
        var agent = new LifecycleHarness();
        agent.Store.Save(agent.Api.ExistingDevice(claimed: true));
        agent.Start();
        await agent.WaitForPhaseAsync(AgentPhase.Online);

        await agent.DisposeAsync();

        Assert.Equal(AgentPhase.Stopped, agent.Lifecycle.Phase);
        Assert.Equal(1, agent.Channels.Disposed);
    }
}
