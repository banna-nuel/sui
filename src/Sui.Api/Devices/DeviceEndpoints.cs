using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Sui.Api.Common;
using Sui.Api.Pairing;
using Sui.Api.Security;
using Sui.Api.Setup;
using Sui.Shared.Devices;
using Sui.Shared.Pairing;

namespace Sui.Api.Devices;

public static class DeviceEndpoints
{
    public static IEndpointRouteBuilder MapDeviceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/devices").WithTags("PCs");

        // --- Lo usa el agente del PC (sin cuenta): límite por IP ---

        group.MapPost("/register", RegisterAsync)
            .WithSummary("El agente se registra en su primer arranque (sin cuenta todavía).")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Devices)
            .WithValidation<RegisterDeviceRequest>();

        group.MapPost("/token", IssueTokenAsync)
            .WithSummary("El agente obtiene un token de acceso con su id y su secreto.")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Devices)
            .WithValidation<DeviceTokenRequest>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        // --- Lo usa el agente con su token de PC: límite por PC ---

        group.MapGet("/self", GetSelfAsync)
            .WithSummary("El agente consulta si ya está vinculado, su estado y su token de vinculación.")
            .RequireAuthorization(SuiPolicies.Device)
            .RequireRateLimiting(RateLimitPolicies.Agent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/self/claim-token", RenewClaimTokenAsync)
            .WithSummary("El agente pide un token de vinculación nuevo (solo si aún no está vinculado).")
            .RequireAuthorization(SuiPolicies.Device)
            .RequireRateLimiting(RateLimitPolicies.Agent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // --- Lo usa la persona con sesión iniciada: límite por usuario ---

        group.MapDelete("/{deviceId:guid}", RemoveAsync)
            .WithSummary("Desvincula el PC de la cuenta. Habrá que volver a vincularlo desde el agente.")
            .RequireAuthorization(SuiPolicies.User)
            .RequireRateLimiting(RateLimitPolicies.Account)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("", ListAsync)
            .WithSummary("PCs de la cuenta con su estado, en línea o no, enlace activo y código pendiente.")
            .RequireAuthorization(SuiPolicies.User)
            .RequireRateLimiting(RateLimitPolicies.Account);

        group.MapGet("/claim-info", GetClaimInfoAsync)
            .WithSummary("Nombre del PC de un enlace de vinculación, sin consumirlo (página /vincular).")
            .RequireAuthorization(SuiPolicies.User)
            .RequireRateLimiting(RateLimitPolicies.Account)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/claim", ClaimAsync)
            .WithSummary("El usuario vincula el PC a su cuenta (botón \"Vincular este PC\" de la web).")
            .RequireAuthorization(SuiPolicies.User)
            .RequireRateLimiting(RateLimitPolicies.Account)
            .WithValidation<ClaimDeviceRequest>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{deviceId:guid}/pause", PauseAsync)
            .WithSummary("Pausa el agente: no se pueden generar códigos y el PC no aceptará órdenes.")
            .RequireAuthorization(SuiPolicies.User)
            .RequireRateLimiting(RateLimitPolicies.Account)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{deviceId:guid}/resume", ResumeAsync)
            .WithSummary("Reanuda un agente en pausa.")
            .RequireAuthorization(SuiPolicies.User)
            .RequireRateLimiting(RateLimitPolicies.Account)
            .ProducesProblem(StatusCodes.Status404NotFound);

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

    private static async Task<Ok<IReadOnlyList<DeviceOverviewDto>>> ListAsync(ClaimsPrincipal user, LinkService links)
    {
        var devices = await links.GetDeviceOverviewsAsync(user.GetUserId());
        return TypedResults.Ok(devices);
    }

    private static async Task<Ok<ClaimInfoResponse>> GetClaimInfoAsync(
        [FromQuery(Name = "d")] string? claimToken, DeviceService devices)
    {
        if (string.IsNullOrWhiteSpace(claimToken))
        {
            throw Errors.InvalidClaimToken();
        }

        var info = await devices.GetClaimInfoAsync(claimToken);
        return TypedResults.Ok(info);
    }

    private static async Task<Ok<DeviceDto>> ClaimAsync(
        ClaimDeviceRequest request, ClaimsPrincipal user, DeviceService devices)
    {
        var device = await devices.ClaimAsync(user.GetUserId(), request.ClaimToken);
        return TypedResults.Ok(device);
    }

    private static async Task<Ok<DeviceSelfResponse>> GetSelfAsync(ClaimsPrincipal device, DeviceService devices)
    {
        var self = await devices.GetSelfAsync(device.GetDeviceId());
        return TypedResults.Ok(self);
    }

    private static async Task<Ok<ClaimTokenResponse>> RenewClaimTokenAsync(ClaimsPrincipal device, DeviceService devices)
    {
        var claimToken = await devices.RenewClaimTokenAsync(device.GetDeviceId());
        return TypedResults.Ok(claimToken);
    }

    private static async Task<NoContent> RemoveAsync(Guid deviceId, ClaimsPrincipal user, DeviceService devices)
    {
        await devices.RemoveAsync(user.GetUserId(), deviceId);
        return TypedResults.NoContent();
    }

    private static async Task<Ok<DeviceDto>> PauseAsync(Guid deviceId, ClaimsPrincipal user, DeviceService devices)
    {
        var device = await devices.PauseAsync(user.GetUserId(), deviceId);
        return TypedResults.Ok(device);
    }

    private static async Task<Ok<DeviceDto>> ResumeAsync(Guid deviceId, ClaimsPrincipal user, DeviceService devices)
    {
        var device = await devices.ResumeAsync(user.GetUserId(), deviceId);
        return TypedResults.Ok(device);
    }
}
