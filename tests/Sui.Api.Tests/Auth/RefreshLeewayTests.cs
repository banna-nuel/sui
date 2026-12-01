using Sui.Api.Auth;
using Sui.Api.Common;
using Sui.Api.Tests.TestSupport;
using Sui.Shared.Auth;
using Sui.Shared.Errors;

namespace Sui.Api.Tests.Auth;

/// <summary>
/// Tolerancia del refresh: reusar el token inmediatamente anterior dentro de 10 s (con su sucesor
/// sin usar) es un reintento de red; cualquier otro reuso se trata como robo.
/// </summary>
public class RefreshLeewayTests
{
    [Fact]
    public async Task RetryWithinTheWindow_IssuesANewPair_AndTheIntermediateTokenStopsWorking()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var first = await LoginAsync(context);
        var second = await RefreshAsync(context, first.RefreshToken);

        context.Time.Advance(TimeSpan.FromSeconds(5));
        var third = await RefreshAsync(context, first.RefreshToken);

        Assert.NotEqual(second.RefreshToken, third.RefreshToken);
        await AssertInvalidAsync(context, second.RefreshToken);
        var fourth = await RefreshAsync(context, third.RefreshToken);
        Assert.Equal(first.Session.Id, fourth.Session.Id);
    }

    [Fact]
    public async Task RetryOutsideTheWindow_RevokesTheSession()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var first = await LoginAsync(context);
        var second = await RefreshAsync(context, first.RefreshToken);

        context.Time.Advance(TimeSpan.FromSeconds(11));

        await AssertInvalidAsync(context, first.RefreshToken);
        await AssertInvalidAsync(context, second.RefreshToken);
    }

    [Fact]
    public async Task RetryAfterTheSuccessorWasUsed_RevokesTheSession()
    {
        await using var context = await PairingTestContext.CreateAsync();
        var first = await LoginAsync(context);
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
        var first = await LoginAsync(context);
        var second = await RefreshAsync(context, first.RefreshToken);
        var third = await RefreshAsync(context, first.RefreshToken);

        await AssertInvalidAsync(context, second.RefreshToken);

        var fourth = await RefreshAsync(context, third.RefreshToken);
        Assert.False(string.IsNullOrEmpty(fourth.RefreshToken));
    }

    private static async Task<AuthResult> LoginAsync(PairingTestContext context)
    {
        var email = $"leeway-{Guid.NewGuid():N}@sui.test";
        const string password = "contrasena-de-prueba-123";
        await context.WithAuthAsync(auth => auth.RegisterAsync(new RegisterRequest { Email = email, Password = password }));
        return await context.WithAuthAsync(auth =>
            auth.LoginAsync(new LoginRequest { Email = email, Password = password, Client = ClientType.Mobile }));
    }

    private static Task<AuthResult> RefreshAsync(PairingTestContext context, string refreshToken) =>
        context.WithAuthAsync(auth => auth.RefreshAsync(refreshToken));

    private static async Task AssertInvalidAsync(PairingTestContext context, string refreshToken)
    {
        var error = await Assert.ThrowsAsync<SuiException>(() => RefreshAsync(context, refreshToken));
        Assert.Equal(ErrorCodes.AuthInvalidRefreshToken, error.Code);
    }
}
