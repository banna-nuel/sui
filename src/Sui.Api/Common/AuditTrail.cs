using Sui.Api.Data;
using Sui.Api.Data.Entities;

namespace Sui.Api.Common;

/// <summary>Tipos de evento de auditoría.</summary>
public static class AuditEvents
{
    public const string UserRegistered = "user.registered";
    public const string LoginSucceeded = "auth.login";
    public const string LoginFailed = "auth.login_failed";
    public const string Logout = "auth.logout";
    public const string RefreshReuseDetected = "auth.refresh_reuse_detected";
    public const string DeviceRegistered = "device.registered";
    public const string DeviceClaimed = "device.claimed";
    public const string DeviceAuthFailed = "device.auth_failed";
    public const string DevicePaused = "device.paused";
    public const string DeviceResumed = "device.resumed";
    public const string DeviceRemoved = "device.removed";
    public const string ClaimTokenRenewed = "device.claim_token_renewed";
    public const string RefreshRetryAccepted = "auth.refresh_retry_accepted";
    public const string PairingCodeCreated = "pairing.code_created";
    public const string PairingRedeemed = "pairing.redeemed";
    public const string PairingRedeemFailed = "pairing.redeem_failed";
    public const string PairingLockedOut = "pairing.locked_out";
    public const string LinkRevoked = "link.revoked";
    public const string DisconnectAll = "pairing.disconnect_all";
}

/// <summary>
/// Agrega registros de auditoría al contexto de base de datos. Se guardan con el siguiente
/// SaveChanges del servicio que los creó. Nunca se escriben contraseñas, tokens ni códigos.
/// </summary>
public sealed class AuditTrail(SuiDbContext db, IHttpContextAccessor httpContextAccessor, TimeProvider time)
{
    public void Record(string eventType, Guid? userId, string? detail = null)
    {
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            EventType = eventType,
            Detail = detail,
            IpAddress = httpContextAccessor.HttpContext?.GetClientIp(),
            CreatedAt = time.GetUtcNow().UtcDateTime,
        });
    }
}

public static class HttpContextExtensions
{
    /// <summary>
    /// IP del cliente. Detrás de un proxy (Azure) habrá que configurar los headers reenviados (Fase 8).
    /// </summary>
    public static string? GetClientIp(this HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString();
}
