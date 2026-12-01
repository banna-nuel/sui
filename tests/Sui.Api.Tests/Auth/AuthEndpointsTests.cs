using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sui.Api.Data;
using Sui.Api.Tests.TestSupport;
using Sui.Shared.Auth;
using Sui.Shared.Errors;

namespace Sui.Api.Tests.Auth;

public class AuthEndpointsTests(SuiApiFactory factory) : IClassFixture<SuiApiFactory>
{
    private readonly TestApi _api = new(factory.CreateClient());

    [Fact]
    public async Task Register_ThenLoginAsMobile_ReturnsAccessAndRefreshTokens()
    {
        var email = TestApi.NewEmail();

        var register = await _api.PostAsync(
            "/api/auth/register", new RegisterRequest { Email = email, Password = TestApi.Password });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var auth = await _api.LoginAsync(email, ClientType.Mobile);
        Assert.False(string.IsNullOrEmpty(auth.AccessToken));
        Assert.False(string.IsNullOrEmpty(auth.RefreshToken));
        Assert.Equal(email, auth.User.Email);
        Assert.True(auth.AccessTokenExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task Register_SameEmailWithDifferentCase_Returns409()
    {
        var email = TestApi.NewEmail();
        await _api.RegisterAsync(email);

        var response = await _api.PostAsync(
            "/api/auth/register", new RegisterRequest { Email = email.ToUpperInvariant(), Password = TestApi.Password });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(ErrorCodes.AuthEmailTaken, await TestApi.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task Register_InvalidData_Returns400WithErrorsPerField()
    {
        var response = await _api.PostAsync(
            "/api/auth/register", new RegisterRequest { Email = "no-es-un-email", Password = "corta" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = problem.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("email", out _));
        Assert.True(errors.TryGetProperty("password", out _));
        Assert.Equal(ErrorCodes.ValidationFailed, problem.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var email = TestApi.NewEmail();
        await _api.RegisterAsync(email);

        var response = await _api.PostAsync("/api/auth/login",
            new LoginRequest { Email = email, Password = "otra-contrasena-123", Client = ClientType.Mobile });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(ErrorCodes.AuthInvalidCredentials, await TestApi.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsTheSameErrorAsAWrongPassword()
    {
        var response = await _api.PostAsync("/api/auth/login",
            new LoginRequest { Email = TestApi.NewEmail(), Password = TestApi.Password, Client = ClientType.Mobile });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(ErrorCodes.AuthInvalidCredentials, await TestApi.ReadErrorCodeAsync(response));
    }

    [Fact]
    public async Task Login_AsWeb_SetsAnHttpOnlyCookie_AndOmitsTheRefreshTokenFromTheBody()
    {
        var api = new TestApi(factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false }));
        var email = TestApi.NewEmail();
        await api.RegisterAsync(email);

        var response = await api.PostAsync("/api/auth/login",
            new LoginRequest { Email = email, Password = TestApi.Password, Client = ClientType.Web });
        var auth = await TestApi.ReadAsync<AuthResponse>(response);

        Assert.Null(auth.RefreshToken);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("sui_refresh=", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/auth", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Refresh_AsWeb_UsesTheCookie()
    {
        // https: la cookie es Secure y el cliente solo la envía por https.
        var api = new TestApi(factory.CreateClient(
            new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") }));
        var email = TestApi.NewEmail();
        await api.RegisterAsync(email);
        await api.LoginAsync(email, ClientType.Web);

        var auth = await TestApi.ReadAsync<AuthResponse>(await api.PostAsync("/api/auth/refresh"));

        Assert.False(string.IsNullOrEmpty(auth.AccessToken));
        Assert.Null(auth.RefreshToken);
    }

    [Fact]
    public async Task Refresh_RotatesTheToken_AndReusingTheOldOneRevokesTheWholeSession()
    {
        var email = TestApi.NewEmail();
        await _api.RegisterAsync(email);
        var first = await _api.LoginAsync(email, ClientType.Mobile);

        var second = await TestApi.ReadAsync<AuthResponse>(await _api.PostAsync(
            "/api/auth/refresh", new RefreshRequest { RefreshToken = first.RefreshToken }));
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
        Assert.Equal(first.SessionId, second.SessionId);

        // El sucesor ya se usó: reusar el token viejo ya no puede ser un reintento de red.
        var third = await TestApi.ReadAsync<AuthResponse>(await _api.PostAsync(
            "/api/auth/refresh", new RefreshRequest { RefreshToken = second.RefreshToken }));

        // Se trata como un robo...
        var reuse = await _api.PostAsync(
            "/api/auth/refresh", new RefreshRequest { RefreshToken = first.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);

        // ...y se revoca la sesión entera: el token más nuevo tampoco sirve ya.
        var afterReuse = await _api.PostAsync(
            "/api/auth/refresh", new RefreshRequest { RefreshToken = third.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
    }

    [Fact]
    public async Task Logout_InvalidatesTheRefreshToken()
    {
        var email = TestApi.NewEmail();
        await _api.RegisterAsync(email);
        var auth = await _api.LoginAsync(email, ClientType.Mobile);

        var logout = await _api.PostAsync("/api/auth/logout", new LogoutRequest { RefreshToken = auth.RefreshToken });
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var refresh = await _api.PostAsync("/api/auth/refresh", new RefreshRequest { RefreshToken = auth.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401()
    {
        var response = await _api.GetAsync("/api/pairing/status");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Password_IsStoredOnlyAsAHash()
    {
        var email = TestApi.NewEmail();
        await _api.RegisterAsync(email);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SuiDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == email);

        Assert.DoesNotContain(TestApi.Password, user.PasswordHash);
    }
}
