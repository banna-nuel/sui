using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Sui.Api.Data.Entities;
using Sui.Shared.Realtime;

namespace Sui.Api.Security;

public static class SecuritySetup
{
    public static IServiceCollection AddSuiSecurity(this IServiceCollection services)
    {
        // ValidateOnStart: si falta una clave, la API no arranca y el mensaje dice qué falta.
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<SecurityOptions>()
            .BindConfiguration(SecurityOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<SecretHasher>();
        services.AddSingleton<AccessTokenIssuer>();
        // PBKDF2 con los parámetros actuales de ASP.NET Core Identity.
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>(ConfigureJwtBearer);

        services.AddAuthorizationBuilder()
            .AddPolicy(SuiPolicies.User, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(SuiClaimTypes.Actor, SuiActors.User))
            .AddPolicy(SuiPolicies.Device, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(SuiClaimTypes.Actor, SuiActors.Device))
            .AddPolicy(SuiPolicies.HubClient, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(SuiClaimTypes.Actor, SuiActors.User, SuiActors.Device));

        return services;
    }

    private static void ConfigureJwtBearer(JwtBearerOptions bearer, IOptions<JwtOptions> jwtOptions)
    {
        var jwt = jwtOptions.Value;

        // Usar los nombres de claim tal cual ("sub", "sid"), sin traducirlos a los de Microsoft.
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = AccessTokenIssuer.CreateSigningKey(jwt.SigningKey),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = SuiClaimTypes.Subject,
        };
        bearer.Events = new JwtBearerEvents { OnMessageReceived = ReadHubAccessToken };
    }

    /// <summary>
    /// Los navegadores no pueden mandar el header Authorization al abrir un WebSocket, así que
    /// SignalR envía el token en la query string "access_token". Solo se acepta en las rutas de hubs.
    /// </summary>
    private static Task ReadHubAccessToken(MessageReceivedContext context)
    {
        var token = context.Request.Query["access_token"].ToString();
        var isHubRequest = context.HttpContext.Request.Path.StartsWithSegments(HubPaths.Presence);

        if (isHubRequest && !string.IsNullOrEmpty(token))
        {
            context.Token = token;
        }

        return Task.CompletedTask;
    }
}
