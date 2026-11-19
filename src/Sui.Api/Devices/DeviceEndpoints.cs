using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Sui.Api.Common;
using Sui.Api.Security;
using Sui.Api.Setup;
using Sui.Shared.Devices;

namespace Sui.Api.Devices;

public static class DeviceEndpoints
{
    public static IEndpointRouteBuilder MapDeviceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/devices")
            .WithTags("PCs")
            .RequireRateLimiting(RateLimitPolicies.Devices);

        group.MapPost("/register", RegisterAsync)
            .WithSummary("El agente se registra en su primer arranque (sin cuenta todavía).")
            .AllowAnonymous()
            .WithValidation<RegisterDeviceRequest>();

        group.MapPost("/token", IssueTokenAsync)
            .WithSummary("El agente obtiene un token de acceso con su id y su secreto.")
            .AllowAnonymous()
            .WithValidation<DeviceTokenRequest>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/claim", ClaimAsync)
            .WithSummary("El usuario vincula el PC a su cuenta (botón \"Vincular este PC\" de la web).")
            .RequireAuthorization(SuiPolicies.User)
            .WithValidation<ClaimDeviceRequest>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }

    private static async Task<Created<RegisterDeviceResponse>> RegisterAsync(
        RegisterDeviceRequest request, DeviceService devices)
    {
        var registration = await devices.RegisterAsync(request);
        return TypedResults.Created((string?)null, registration);
    }

    private static async Task<Ok<DeviceTokenResponse>> IssueTokenAsync(
        DeviceTokenRequest request, DeviceService devices)
    {
        var token = await devices.IssueTokenAsync(request);
        return TypedResults.Ok(token);
    }

    private static async Task<Ok<DeviceDto>> ClaimAsync(
        ClaimDeviceRequest request, ClaimsPrincipal user, DeviceService devices)
    {
        var device = await devices.ClaimAsync(user.GetUserId(), request.ClaimToken);
        return TypedResults.Ok(device);
    }
}
