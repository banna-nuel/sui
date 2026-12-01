using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Sui.Api.Common;
using Sui.Api.Security;
using Sui.Api.Setup;
using Sui.Shared.Auth;

namespace Sui.Api.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth")
            .WithTags("Autenticación")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth);

        group.MapPost("/register", RegisterAsync)
            .WithSummary("Crea una cuenta con email y contraseña.")
            .WithValidation<RegisterRequest>()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/login", LoginAsync)
            .WithSummary("Inicia sesión. Web: el refresh token llega en una cookie HttpOnly. Móvil: en el cuerpo.")
            .WithValidation<LoginRequest>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/refresh", RefreshAsync)
            .WithSummary("Renueva el token de acceso. Web: sin cuerpo (usa la cookie). Móvil: refreshToken en el cuerpo.")
            .WithValidation<RefreshRequest>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/logout", LogoutAsync)
            .WithSummary("Cierra la sesión y desconecta el celular si tenía un enlace.")
            .WithValidation<LogoutRequest>();

        // Fuera del grupo: requiere sesión y se limita por usuario, no por IP.
        app.MapGet("/api/auth/me", GetMeAsync)
            .WithTags("Autenticación")
            .WithSummary("La cuenta y la sesión actuales (email para mostrar en la web).")
            .RequireAuthorization(SuiPolicies.User)
            .RequireRateLimiting(RateLimitPolicies.Account)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return app;
    }

    private static async Task<Ok<MeResponse>> GetMeAsync(ClaimsPrincipal user, AuthService auth)
    {
        var me = await auth.GetMeAsync(user.GetUserId(), user.GetSessionId());
        return TypedResults.Ok(me);
    }

    private static async Task<Created<UserDto>> RegisterAsync(RegisterRequest request, AuthService auth)
    {
        var user = await auth.RegisterAsync(request);
        return TypedResults.Created((string?)null, user);
    }

    private static async Task<Ok<AuthResponse>> LoginAsync(
        LoginRequest request, AuthService auth, HttpResponse response)
    {
        var result = await auth.LoginAsync(request);
        return TypedResults.Ok(ToResponse(result, response));
    }

    private static async Task<Ok<AuthResponse>> RefreshAsync(
        RefreshRequest? request, AuthService auth, HttpRequest httpRequest, HttpResponse response)
    {
        var refreshToken = request?.RefreshToken
            ?? RefreshTokenCookie.Read(httpRequest)
            ?? throw Errors.InvalidRefreshToken();

        var result = await auth.RefreshAsync(refreshToken);
        return TypedResults.Ok(ToResponse(result, response));
    }

    private static async Task<NoContent> LogoutAsync(
        LogoutRequest? request, AuthService auth, HttpRequest httpRequest, HttpResponse response)
    {
        var refreshToken = request?.RefreshToken ?? RefreshTokenCookie.Read(httpRequest);
        if (refreshToken is not null)
        {
            await auth.LogoutAsync(refreshToken);
        }

        RefreshTokenCookie.Delete(response);
        return TypedResults.NoContent();
    }

    /// <summary>
    /// Web: el refresh token se escribe en la cookie HttpOnly y NO aparece en el cuerpo.
    /// Móvil: va en el cuerpo para guardarlo en SecureStorage.
    /// </summary>
    private static AuthResponse ToResponse(AuthResult result, HttpResponse response)
    {
        string? refreshTokenInBody = result.RefreshToken;

        if (result.Session.ClientType == ClientType.Web)
        {
            RefreshTokenCookie.Write(response, result.RefreshToken, result.RefreshTokenExpiresAt);
            refreshTokenInBody = null;
        }

        return new AuthResponse(
            result.AccessToken.Value,
            result.AccessToken.ExpiresAt,
            refreshTokenInBody,
            result.RefreshTokenExpiresAt,
            result.Session.Id,
            result.Session.User.ToDto());
    }
}
