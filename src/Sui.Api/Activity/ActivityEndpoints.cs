using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Sui.Api.Security;
using Sui.Api.Setup;
using Sui.Shared.Activity;

namespace Sui.Api.Activity;

public static class ActivityEndpoints
{
    public static IEndpointRouteBuilder MapActivityEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/activity", GetPageAsync)
            .WithTags("Actividad")
            .WithSummary("Eventos recientes de la cuenta, del más nuevo al más viejo. Paginación con 'before'.")
            .RequireAuthorization(SuiPolicies.User)
            .RequireRateLimiting(RateLimitPolicies.Account);

        return app;
    }

    private static async Task<Ok<ActivityPageResponse>> GetPageAsync(
        int? take, DateTime? before, ClaimsPrincipal user, ActivityService activity)
    {
        var page = await activity.GetPageAsync(user.GetUserId(), take, before);
        return TypedResults.Ok(page);
    }
}
