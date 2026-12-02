using Sui.Api.Auth;
using Sui.Api.Common;
using Sui.Api.Tests.TestSupport;
using Sui.Shared.Auth;
using Sui.Shared.Errors;

namespace Sui.Api.Tests.Auth;

/// <summary>
/// Tolerancia del refresh: reusar el token inmediatamente anterior dentro de la ventana de su cliente
/// (10 s en la web, 30 s en el celular) con su sucesor sin usar es un reintento de red; cualquier
/// otro reuso se trata como robo.
/// </summary>
public class RefreshLeewayTests
{
    [Theory]
    [InlineData(ClientType.Web, 9)]
    [InlineData(ClientType.Mobile, 29)]
    public async Task RetryWithinTheClientWindow_IssuesANewPair_AndTheIntermediateTokenStopsWorking(ClientType client, int seconds)
    {
        await using var context = await PairingTestContext.CreateAsync();
        var first = await LoginAsync(context, client);
        var second = await RefreshAsync(context, first.RefreshToken);

        context.Time.Advance(TimeSpan.FromSeconds(seconds));
        var third = await RefreshAsync(context, first.RefreshToken);

        Assert.NotEqual(second.RefreshToken, third.RefreshToken);
        await AssertInvalidAsync(context, second.RefreshToken);
        var fourth = await RefreshAsync(context, third.RefreshToken);
        Assert.Equal(first.Session.Id, fourth.Session.Id);
    }

    [Theory]
    [InlineData(ClientType.Web, 11)]
    [InlineData(ClientType.Mobile, 31)]
    public async Task RetryOutsideTheClientWindow_RevokesTheSession(ClientType client, int seconds)
    {
        await using var context = await PairingTestContext.CreateAsync();
        var first = await LoginAsync(context, client);
        var second = await RefreshAsync(context, first.RefreshToken);

        context.Time.Advance(TimeSpan.FromSeconds(seconds));

        await AssertInvalidAsync(context, first.RefreshToken);
        await AssertInvalidAsync(context, second.RefreshToken);
    }

    [Fact]
    public async Task TheSameDelay_IsARetryOnTheMobile_ButNotOnTheWeb()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var web = await LoginAsync(context, ClientType.Web);
        var mobile = await LoginAsync(context, ClientType.Mobile);
        await RefreshAsync(context, web.RefreshToken);
        await RefreshAsync(context, mobile.RefreshToken);

        context.Time.Advance(TimeSpan.FromSeconds(20));

        await AssertInvalidAsync(context, web.RefreshToken);
        Assert.False(string.IsNullOrEmpty((await RefreshAsync(context, mobile.RefreshToken)).RefreshToken));
    }

    [Fact]
    public async Task RetryAfterTheSuccessorWasUsed_RevokesTheSession()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var first = await LoginAsync(context, ClientType.Mobile);
        var second = await RefreshAsync(context, first.RefreshToken);
        var third = await RefreshAsync(context, second.RefreshToken);

        context.Time.Advance(TimeSpan.FromSeconds(1));

        await AssertInvalidAsync(context, first.RefreshToken);
        await AssertInvalidAsync(context, third.RefreshToken);
    }

    [Fact]
    public async Task TheIntermediateTokenIsInvalid_ButPresentingItDoesNotRevokeTheSession()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var first = await LoginAsync(context, ClientType.Mobile);
        var second = await RefreshAsync(context, first.RefreshToken);
        var third = await RefreshAsync(context, first.RefreshToken);

        await AssertInvalidAsync(context, second.RefreshToken);

        var fourth = await RefreshAsync(context, third.RefreshToken);
        Assert.False(string.IsNullOrEmpty(fourth.RefreshToken));
    }

    private static async Task<AuthResult> LoginAsync(PairingTestContext context, ClientType client)
    {
        var email = $"leeway-{Guid.NewGuid():N}@sui.test";
        const string password = "contrasena-de-prueba-123";
        await context.WithAuthAsync(auth => auth.RegisterAsync(new RegisterRequest { Email = email, Password = password }));
        return await context.WithAuthAsync(auth =>
            auth.LoginAsync(new LoginRequest { Email = email, Password = password, Client = client }));
    }

    private static Task<AuthResult> RefreshAsync(PairingTestContext context, string refreshToken) =>
        context.WithAuthAsync(auth => auth.RefreshAsync(refreshToken));

    private static async Task AssertInvalidAsync(PairingTestContext context, string refreshToken)
    {
        var error = await Assert.ThrowsAsync<SuiException>(() => RefreshAsync(context, refreshToken));
        Assert.Equal(ErrorCodes.AuthInvalidRefreshToken, error.Code);
    }
}
