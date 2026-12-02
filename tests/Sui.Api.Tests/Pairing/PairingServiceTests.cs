using Microsoft.EntityFrameworkCore;
using Sui.Api.Common;
using Sui.Api.Tests.TestSupport;
using Sui.Shared.Errors;
using Sui.Shared.Pairing;

namespace Sui.Api.Tests.Pairing;

public class PairingServiceTests
{
    // --- Generar código ---

    [Fact]
    public async Task CreateSession_ReturnsGroupedCode_DeepLink_AndFiveMinuteExpiry()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();

        var session = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));

        Assert.Matches("^[A-HJKMNP-Z2-9]{4}-[A-HJKMNP-Z2-9]{4}$", session.Code);
        var rawCode = session.Code.Replace("-", "");
        Assert.Equal($"sui://pair?c={rawCode}", session.QrPayload);
        Assert.Equal($"https://sui.test/emparejar?c={rawCode}", session.FallbackUrl);
        Assert.Equal(PairingTestContext.StartTime.UtcDateTime.AddMinutes(5), session.ExpiresAt);
    }

    [Fact]
    public async Task CreateSession_StoresOnlyAHashOfTheCode()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();

        var session = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));

        await using var db = context.Database.CreateContext();
        var stored = await db.PairingSessions.SingleAsync();
        var rawCode = session.Code.Replace("-", "");
        Assert.DoesNotContain(rawCode, stored.CodeHash);
        Assert.Equal(context.Hasher.Hash(rawCode), stored.CodeHash);
    }

    [Fact]
    public async Task CreateSession_ForAPcOfAnotherAccount_IsNotFound()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var ana = await context.CreateAccountAsync("ana");
        var beto = await context.CreateAccountAsync("beto");

        await AssertFailsAsync(ErrorCodes.DeviceNotFound,
            () => context.WithPairingAsync(p => p.CreateSessionAsync(beto.UserId, ana.DeviceId)));
    }

    // --- Canjear código ---

    [Fact]
    public async Task Redeem_ValidCode_CreatesActiveLink_AndNotifies()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();
        var session = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));

        var link = await context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, session.Code));

        Assert.Equal(LinkStatus.Active, link.Status);
        Assert.Equal(account.DeviceId, link.DeviceId);
        Assert.Contains(context.Notifier.LinkEvents, e => e.LinkId == link.Id && e.Status == LinkStatus.Active);

        await using var db = context.Database.CreateContext();
        var stored = await db.Links.SingleAsync();
        Assert.Equal(account.MobileSessionId, stored.MobileSessionId);
    }

    [Fact]
    public async Task Redeem_AcceptsLowercaseWithoutDash()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();
        var session = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));
        var typed = session.Code.Replace("-", "").ToLowerInvariant();

        var link = await context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, typed));

        Assert.Equal(LinkStatus.Active, link.Status);
    }

    [Fact]
    public async Task Redeem_OneSecondBeforeExpiry_Works()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();
        var session = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));

        context.Time.Advance(TimeSpan.FromMinutes(5) - TimeSpan.FromSeconds(1));

        var link = await context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, session.Code));
        Assert.Equal(LinkStatus.Active, link.Status);
    }

    [Fact]
    public async Task Redeem_AfterFiveMinutes_IsRejectedAsExpired()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();
        var session = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));

        context.Time.Advance(TimeSpan.FromMinutes(5));

        await AssertFailsAsync(ErrorCodes.PairingInvalidCode,
            () => context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, session.Code)));
    }

    [Fact]
    public async Task Redeem_SameCodeTwice_SecondTimeIsRejected()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();
        var session = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));
        await context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, session.Code));

        var otherPhone = await context.AddMobileSessionAsync(account);

        await AssertFailsAsync(ErrorCodes.PairingInvalidCode,
            () => context.WithPairingAsync(p => p.RedeemAsync(otherPhone, session.Code)));
    }

    [Fact]
    public async Task CreateSession_AgainForTheSamePc_InvalidatesThePreviousCode()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();
        var first = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));
        var second = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));

        await AssertFailsAsync(ErrorCodes.PairingInvalidCode,
            () => context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, first.Code)));

        var link = await context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, second.Code));
        Assert.Equal(LinkStatus.Active, link.Status);
    }

    [Fact]
    public async Task Redeem_CodeOfAnotherAccount_IsRejected()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var ana = await context.CreateAccountAsync("ana");
        var beto = await context.CreateAccountAsync("beto");
        var anasCode = await context.WithPairingAsync(p => p.CreateSessionAsync(ana.UserId, ana.DeviceId));

        await AssertFailsAsync(ErrorCodes.PairingInvalidCode,
            () => context.WithPairingAsync(p => p.RedeemAsync(beto.Mobile, anasCode.Code)));
    }

    [Fact]
    public async Task Redeem_FromTheWeb_IsForbidden()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();
        var session = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));

        var error = await AssertFailsAsync(ErrorCodes.PairingMobileOnly,
            () => context.WithPairingAsync(p => p.RedeemAsync(account.Web, session.Code)));
        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task Redeem_FromARevokedMobileSession_IsRejected()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();
        var session = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));

        await using (var db = context.Database.CreateContext())
        {
            var mobileSession = await db.UserSessions.SingleAsync(s => s.Id == account.MobileSessionId);
            mobileSession.RevokedAt = context.Time.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync();
        }

        await AssertFailsAsync(ErrorCodes.AuthSessionRevoked,
            () => context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, session.Code)));
    }

    // --- Límite de intentos ---

    [Fact]
    public async Task Redeem_AfterFiveFailures_IsLockedOut_EvenWithTheRightCode()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();
        var session = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await AssertFailsAsync(ErrorCodes.PairingInvalidCode,
                () => context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, "ZZZZ-ZZZZ")));
        }

        var error = await AssertFailsAsync(ErrorCodes.PairingTooManyAttempts,
            () => context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, session.Code)));
        Assert.Equal(429, error.StatusCode);
        Assert.True(error.RetryAfter > TimeSpan.Zero);
    }

    [Fact]
    public async Task Redeem_LockoutEnds_AfterTheWindow()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await AssertFailsAsync(ErrorCodes.PairingInvalidCode,
                () => context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, "ZZZZ-ZZZZ")));
        }

        context.Time.Advance(TimeSpan.FromMinutes(15));
        var session = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));

        var link = await context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, session.Code));
        Assert.Equal(LinkStatus.Active, link.Status);
    }

    // --- Enlaces y revocación ---

    [Fact]
    public async Task Redeem_NewPhoneForTheSamePc_RevokesThePreviousLink()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();
        var firstCode = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));
        var firstLink = await context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, firstCode.Code));

        var otherPhone = await context.AddMobileSessionAsync(account);
        var secondCode = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));
        await context.WithPairingAsync(p => p.RedeemAsync(otherPhone, secondCode.Code));

        await using var db = context.Database.CreateContext();
        var previous = await db.Links.SingleAsync(l => l.Id == firstLink.Id);
        Assert.Equal(LinkStatus.Revoked, previous.Status);
        Assert.Contains(context.Notifier.LinkEvents, e => e.LinkId == firstLink.Id && e.Status == LinkStatus.Revoked);
    }

    [Fact]
    public async Task Revoke_MarksTheLinkRevoked_AndNotifies()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();
        var session = await context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId));
        var link = await context.WithPairingAsync(p => p.RedeemAsync(account.Mobile, session.Code));

        var revoked = await context.WithLinksAsync(l => l.RevokeAsync(account.UserId, link.Id));

        Assert.Equal(LinkStatus.Revoked, revoked.Status);
        Assert.Equal(context.Time.GetUtcNow().UtcDateTime, revoked.RevokedAt);
        Assert.Contains(context.Notifier.LinkEvents, e => e.LinkId == link.Id && e.Status == LinkStatus.Revoked);

        var status = await context.WithLinksAsync(l => l.GetStatusAsync(account.UserId, account.MobileSessionId));
        Assert.Null(status.CurrentSessionLink);
    }

    [Fact]
    public async Task Revoke_LinkOfAnotherAccount_IsNotFound()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var ana = await context.CreateAccountAsync("ana");
        var beto = await context.CreateAccountAsync("beto");
        var session = await context.WithPairingAsync(p => p.CreateSessionAsync(ana.UserId, ana.DeviceId));
        var link = await context.WithPairingAsync(p => p.RedeemAsync(ana.Mobile, session.Code));

        await AssertFailsAsync(ErrorCodes.LinkNotFound,
            () => context.WithLinksAsync(l => l.RevokeAsync(beto.UserId, link.Id)));
    }

    private static async Task<SuiException> AssertFailsAsync(string expectedCode, Func<Task> action)
    {
        var error = await Assert.ThrowsAsync<SuiException>(action);
        Assert.Equal(expectedCode, error.Code);
        return error;
    }

    [Fact]
    public async Task CreateSession_WithThePcOffline_IsRejected()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var account = await context.CreateAccountAsync();
        context.Presence.RemoveDeviceConnection(account.DeviceId);

        var error = await Assert.ThrowsAsync<SuiException>(
            () => context.WithPairingAsync(p => p.CreateSessionAsync(account.UserId, account.DeviceId)));

        Assert.Equal(ErrorCodes.DeviceOffline, error.Code);
        Assert.Equal(409, error.StatusCode);
    }
}
