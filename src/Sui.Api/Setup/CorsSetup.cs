using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;
using Sui.Api.Common;

namespace Sui.Api.Setup;

public static class CorsSetup
{
    public const string PolicyName = "SuiWebApp";

    /// <summary>
    /// Solo los orígenes de WebApp:AllowedOrigins pueden llamar a la API desde un navegador.
    /// AllowCredentials es necesario para la cookie del refresh token y para SignalR.
    /// </summary>
    public static IServiceCollection AddSuiCors(this IServiceCollection services)
    {
        services.AddCors();
        services.AddOptions<CorsOptions>()
            .Configure<IOptions<WebAppOptions>>((cors, webApp) =>
                cors.AddPolicy(PolicyName, policy => policy
                    .WithOrigins(webApp.Value.AllowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials()));

        return services;
    }
}
