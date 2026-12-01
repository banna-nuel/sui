using Sui.Api.Common;
using Sui.Api.Tests.TestSupport;
using Sui.Shared.Devices;
using Sui.Shared.Errors;

namespace Sui.Api.Tests.Devices;

public class DeviceServiceTests
{
    [Fact]
    public async Task ClaimInfo_AfterTheClaimLinkExpires_SaysItExpired()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var registration = await context.WithDevicesAsync(d =>
            d.RegisterAsync(new RegisterDeviceRequest { Name = "PC de prueba" }));

        context.Time.Advance(TimeSpan.FromMinutes(10));

        var error = await Assert.ThrowsAsync<SuiException>(() =>
            context.WithDevicesAsync(d => d.GetClaimInfoAsync(registration.ClaimToken)));
        Assert.Equal(ErrorCodes.DeviceClaimTokenExpired, error.Code);
    }

    [Fact]
    public async Task ClaimInfo_JustBeforeExpiry_ShowsTheName()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var registration = await context.WithDevicesAsync(d =>
            d.RegisterAsync(new RegisterDeviceRequest { Name = "PC de prueba" }));

        context.Time.Advance(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(1));

        var info = await context.WithDevicesAsync(d => d.GetClaimInfoAsync(registration.ClaimToken));
        Assert.Equal("PC de prueba", info.DeviceName);
    }

    [Fact]
    public async Task Pause_And_Resume_NotifyTheNewStatus()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();

        await context.WithDevicesAsync(d => d.PauseAsync(account.UserId, account.DeviceId));
        await context.WithDevicesAsync(d => d.ResumeAsync(account.UserId, account.DeviceId));

        Assert.Collection(
            context.Notifier.StatusEvents,
            first => Assert.Equal(DeviceStatus.Paused, first.Status),
            second => Assert.Equal(DeviceStatus.Active, second.Status));
    }

    [Fact]
    public async Task Pause_Twice_NotifiesOnlyOnce()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();

        await context.WithDevicesAsync(d => d.PauseAsync(account.UserId, account.DeviceId));
        var second = await context.WithDevicesAsync(d => d.PauseAsync(account.UserId, account.DeviceId));

        Assert.Equal(DeviceStatus.Paused, second.Status);
        Assert.Single(context.Notifier.StatusEvents);
    }
}
