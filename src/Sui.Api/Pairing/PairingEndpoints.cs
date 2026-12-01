using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Sui.Api.Common;
using Sui.Api.Security;
using Sui.Api.Setup;
using Sui.Shared.Pairing;

namespace Sui.Api.Pairing;

public static class PairingEndpoints
{
    public static IEndpointRouteBuilder MapPairingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/pairing")
            .WithTags("Emparejamiento")
            .RequireAuthorization(SuiPolicies.User);

        group.MapPost("/sessions", CreateSessionAsync)
            .WithSummary("Genera un código de emparejamiento (y el contenido del QR) para un PC. Lo usa la web.")
            .RequireRateLimiting(RateLimitPolicies.Pairing)
            .WithValidation<CreatePairingSessionRequest>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/redeem", RedeemAsync)
            .WithSummary("Canjea un código y enlaza el celular con el PC. Lo usa la app móvil.")
            .RequireRateLimiting(RateLimitPolicies.Pairing)
            .WithValidation<RedeemPairingCodeRequest>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapPost("/links/{linkId:guid}/revoke", RevokeLinkAsync)
            .WithSummary("Desconecta un enlace. Lo pueden usar la web y el celular.")
            .RequireRateLimiting(RateLimitPolicies.Account)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/disconnect-all", DisconnectAllAsync)
            .WithSummary("Desconecta todos los celulares de la cuenta.")
            .RequireRateLimiting(RateLimitPolicies.Account);

        group.MapGet("/status", GetStatusAsync)
            .WithSummary("Estado de los PCs de la cuenta, sus enlaces y el enlace de esta sesión.")
            .RequireRateLimiting(RateLimitPolicies.Account);

        return app;
    }

    private static async Task<Created<PairingSessionResponse>> CreateSessionAsync(
        CreatePairingSessionRequest request, ClaimsPrincipal user, PairingService pairing)
    {
        var session = await pairing.CreateSessionAsync(user.GetUserId(), request.DeviceId);
        return TypedResults.Created((string?)null, session);
    }

    private static async Task<Ok<LinkDto>> RedeemAsync(
        RedeemPairingCodeRequest request, HttpContext httpContext, PairingService pairing)
    {
        var link = await pairing.RedeemAsync(PairingCaller.From(httpContext), request.Code);
        return TypedResults.Ok(link);
    }

    private static async Task<Ok<LinkDto>> RevokeLinkAsync(Guid linkId, ClaimsPrincipal user, LinkService links)
    {
        var link = await links.RevokeAsync(user.GetUserId(), linkId);
        return TypedResults.Ok(link);
    }

    private static async Task<Ok<DisconnectAllResponse>> DisconnectAllAsync(ClaimsPrincipal user, LinkService links)
    {
        var result = await links.DisconnectAllAsync(user.GetUserId());
        return TypedResults.Ok(result);
    }

    private static async Task<Ok<PairingStatusResponse>> GetStatusAsync(ClaimsPrincipal user, LinkService links)
    {
        var status = await links.GetStatusAsync(user.GetUserId(), user.GetSessionId());
        return TypedResults.Ok(status);
    }
}
