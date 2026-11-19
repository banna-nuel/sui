using System.Security.Claims;
using Sui.Shared.Auth;

namespace Sui.Api.Security;

/// <summary>Nombres de los claims que Sui pone en sus tokens de acceso.</summary>
public static class SuiClaimTypes
{
    /// <summary>Id del usuario o del PC, según <see cref="Actor"/>.</summary>
    public const string Subject = "sub";

    /// <summary>Id de la sesión (<c>UserSession</c>). Solo en tokens de usuario.</summary>
    public const string SessionId = "sid";

    /// <summary>"user" o "device".</summary>
    public const string Actor = "sui_actor";

    /// <summary>"Web" o "Mobile". Solo en tokens de usuario.</summary>
    public const string Client = "sui_client";
}

public static class SuiActors
{
    public const string User = "user";
    public const string Device = "device";
}

public static class SuiPolicies
{
    /// <summary>Una persona con sesión iniciada (web o móvil).</summary>
    public const string User = "SuiUser";

    /// <summary>El agente de un PC.</summary>
    public const string Device = "SuiDevice";

    /// <summary>Cualquiera de los dos: lo usan los hubs de SignalR.</summary>
    public const string HubClient = "SuiHubClient";
}

public static class ClaimsPrincipalExtensions
{
    public static bool IsDevice(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(SuiClaimTypes.Actor) == SuiActors.Device;

    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        principal.IsDevice()
            ? throw new InvalidOperationException("El token es de un PC, no de un usuario.")
            : GetGuid(principal, SuiClaimTypes.Subject);

    public static Guid GetDeviceId(this ClaimsPrincipal principal) =>
        principal.IsDevice()
            ? GetGuid(principal, SuiClaimTypes.Subject)
            : throw new InvalidOperationException("El token es de un usuario, no de un PC.");

    public static Guid GetSessionId(this ClaimsPrincipal principal) =>
        GetGuid(principal, SuiClaimTypes.SessionId);

    public static ClientType GetClientType(this ClaimsPrincipal principal) =>
        Enum.Parse<ClientType>(principal.FindFirstValue(SuiClaimTypes.Client)
            ?? throw new InvalidOperationException("El token no indica el tipo de cliente."));

    private static Guid GetGuid(ClaimsPrincipal principal, string claimType) =>
        Guid.Parse(principal.FindFirstValue(claimType)
            ?? throw new InvalidOperationException($"El token no tiene el claim '{claimType}'."));
}
