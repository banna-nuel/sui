using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Sui.Api.Security;
using Sui.Shared.Errors;

namespace Sui.Api.Setup;

/// <summary>Peticiones por minuto permitidas en cada grupo de endpoints.</summary>
public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimits";

    /// <summary>Registro, login, refresh y logout. Por IP.</summary>
    public int AuthPerMinute { get; set; } = 10;

    /// <summary>Registro del agente y emisión de tokens de PC. Por IP.</summary>
    public int DevicesPerMinute { get; set; } = 10;

    /// <summary>Generar y canjear códigos de emparejamiento. Por usuario.</summary>
    public int PairingPerMinute { get; set; } = 20;

    /// <summary>Consultas y acciones de una cuenta con sesión iniciada (dashboard). Por usuario.</summary>
    public int AccountPerMinute { get; set; } = 120;

    /// <summary>Consultas del agente con su token de PC (estado, renovar vinculación). Por PC.</summary>
    public int AgentPerMinute { get; set; } = 60;
}

public static class RateLimitPolicies
{
    public const string Auth = "auth";
    public const string Devices = "devices";
    public const string Pairing = "pairing";
    public const string Account = "account";
    public const string Agent = "agent";
}

/// <summary>
/// Límite general de peticiones. Es un freno contra abusos; el límite estricto de intentos
/// fallidos de emparejamiento está en <c>FailedAttemptTracker</c>.
/// Los contadores viven en memoria: con varias instancias de la API (Fase 8) habrá que revisarlo.
/// </summary>
public static class RateLimitingSetup
{
    public static IServiceCollection AddSuiRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<RateLimitOptions>().BindConfiguration(RateLimitOptions.SectionName);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = WriteRejectionAsync;

            options.AddPolicy(RateLimitPolicies.Auth, context =>
                PerMinute(context, ByIp(context), limits => limits.AuthPerMinute));
            options.AddPolicy(RateLimitPolicies.Devices, context =>
                PerMinute(context, ByIp(context), limits => limits.DevicesPerMinute));
            options.AddPolicy(RateLimitPolicies.Pairing, context =>
                PerMinute(context, ByUserOrIp(context), limits => limits.PairingPerMinute));
            options.AddPolicy(RateLimitPolicies.Account, context =>
                PerMinute(context, ByUserOrIp(context), limits => limits.AccountPerMinute));
            options.AddPolicy(RateLimitPolicies.Agent, context =>
                PerMinute(context, ByDeviceOrIp(context), limits => limits.AgentPerMinute));
        });

        return services;
    }

    private static RateLimitPartition<string> PerMinute(
        HttpContext context, string partitionKey, Func<RateLimitOptions, int> selectLimit)
    {
        var limits = context.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value;
        var permitLimit = selectLimit(limits);

        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        });
    }

    private static string ByIp(HttpContext context) =>
        "ip:" + (context.Connection.RemoteIpAddress?.ToString() ?? "unknown");

    private static string ByUserOrIp(HttpContext context)
    {
        var isUser = context.User.Identity?.IsAuthenticated == true && !context.User.IsDevice();
        return isUser ? "user:" + context.User.GetUserId() : ByIp(context);
    }

    private static string ByDeviceOrIp(HttpContext context) =>
        context.User.Identity?.IsAuthenticated == true && context.User.IsDevice()
            ? "device:" + context.User.GetDeviceId()
            : ByIp(context);

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;
        httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            var seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
            httpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }

        var problemDetails = httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problemDetails.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Demasiadas peticiones. Espera un momento.",
                Extensions = { ["code"] = ErrorCodes.RateLimited },
            },
        });
    }
}
