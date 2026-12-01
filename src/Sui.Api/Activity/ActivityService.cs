using Microsoft.EntityFrameworkCore;
using Sui.Api.Common;
using Sui.Api.Data;
using Sui.Api.Data.Entities;
using Sui.Shared.Activity;

namespace Sui.Api.Activity;

/// <summary>
/// Actividad reciente de la cuenta, tomada del registro de auditoría.
/// Solo expone el tipo de evento, un texto breve en español y la fecha: nunca IP ni detalles internos.
/// </summary>
public sealed class ActivityService(SuiDbContext db)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;

    /// <summary>
    /// Página del más nuevo al más viejo. El cursor es la fecha del último evento de la página
    /// anterior. Si varios eventos comparten esa fecha exacta, la página los incluye todos para
    /// que ninguno se pierda entre páginas.
    /// </summary>
    public async Task<ActivityPageResponse> GetPageAsync(Guid userId, int? take, DateTime? before)
    {
        var pageSize = Math.Clamp(take ?? DefaultPageSize, 1, MaxPageSize);

        var query = db.AuditLogs.Where(a => a.UserId == userId);
        if (before is { } cursor)
        {
            var cursorUtc = AsUtc(cursor);
            query = query.Where(a => a.CreatedAt < cursorUtc);
        }

        var page = await query
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .Take(pageSize)
            .ToListAsync();

        if (page.Count == pageSize)
        {
            var boundary = page[^1].CreatedAt;
            var alreadyIncluded = page.Select(a => a.Id).ToList();
            var sameInstant = await query
                .Where(a => a.CreatedAt == boundary && !alreadyIncluded.Contains(a.Id))
                .ToListAsync();
            page.AddRange(sameInstant);
        }

        DateTime? nextBefore = null;
        if (page.Count > 0)
        {
            var oldest = page[^1].CreatedAt;
            if (await query.AnyAsync(a => a.CreatedAt < oldest))
            {
                nextBefore = oldest;
            }
        }

        return new ActivityPageResponse(page.Select(ToItem).ToList(), nextBefore);
    }

    private static ActivityItemDto ToItem(AuditLog log) =>
        new(log.Id, log.EventType, Describe(log), log.CreatedAt);

    /// <summary>Texto breve en español para cada tipo de evento.</summary>
    private static string Describe(AuditLog log) => log.EventType switch
    {
        AuditEvents.UserRegistered => "Cuenta creada",
        AuditEvents.LoginSucceeded when log.Detail == "client=Mobile" => "Inicio de sesión en el celular",
        AuditEvents.LoginSucceeded => "Inicio de sesión en la web",
        AuditEvents.LoginFailed => "Intento de inicio de sesión fallido",
        AuditEvents.Logout => "Sesión cerrada",
        AuditEvents.RefreshReuseDetected => "Se cerró una sesión por seguridad",
        AuditEvents.RefreshRetryAccepted => "Sesión renovada tras un reintento de red",
        AuditEvents.DeviceRemoved => "PC desvinculado",
        AuditEvents.DeviceClaimed => "PC vinculado a tu cuenta",
        AuditEvents.DeviceAuthFailed => "Un PC no pudo identificarse",
        AuditEvents.DevicePaused => "Agente en pausa",
        AuditEvents.DeviceResumed => "Agente reanudado",
        AuditEvents.PairingCodeCreated => "Código de emparejamiento generado",
        AuditEvents.PairingRedeemed => "Celular conectado al PC",
        AuditEvents.PairingRedeemFailed => "Código de emparejamiento incorrecto",
        AuditEvents.PairingLockedOut => "Emparejamiento bloqueado por intentos fallidos",
        AuditEvents.LinkRevoked => "Celular desconectado",
        AuditEvents.DisconnectAll => "Se desconectaron todos los celulares",
        _ => "Actividad de la cuenta",
    };

    /// <summary>El cursor llega del cliente; se interpreta siempre en UTC.</summary>
    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
