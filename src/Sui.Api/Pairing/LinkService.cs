using Microsoft.EntityFrameworkCore;
using Sui.Api.Common;
using Sui.Api.Data;
using Sui.Api.Data.Entities;
using Sui.Api.Realtime;
using Sui.Shared.Pairing;

namespace Sui.Api.Pairing;

/// <summary>Consulta y revocación de enlaces celular-PC.</summary>
public sealed class LinkService(
    SuiDbContext db,
    PresenceTracker presence,
    IPresenceNotifier notifier,
    AuditTrail audit,
    TimeProvider time)
{
    /// <summary>"Desconectar" desde la web o el celular. Repetirlo no da error.</summary>
    public async Task<LinkDto> RevokeAsync(Guid userId, Guid linkId)
    {
        var link = await db.Links
            .Include(l => l.Device)
            .SingleOrDefaultAsync(l => l.Id == linkId && l.Device.UserId == userId)
            ?? throw Errors.LinkNotFound();

        if (link.Status == LinkStatus.Active)
        {
            MarkRevoked(link, "disconnected");
            audit.Record(AuditEvents.LinkRevoked, userId, $"link={link.Id}");
            await db.SaveChangesAsync();
            await notifier.LinkStatusChangedAsync(userId, link.ToStatusEvent(presence));
        }

        return link.ToDto(presence);
    }

    /// <summary>Revoca los enlaces activos de una sesión móvil (al cerrar sesión o si se detecta robo).</summary>
    public async Task RevokeAllForSessionAsync(Guid userId, Guid sessionId, string reason)
    {
        var links = await db.Links
            .Where(l => l.MobileSessionId == sessionId && l.Status == LinkStatus.Active)
            .ToListAsync();

        if (links.Count == 0)
        {
            return;
        }

        foreach (var link in links)
        {
            MarkRevoked(link, reason);
            audit.Record(AuditEvents.LinkRevoked, userId, $"link={link.Id} reason={reason}");
        }

        await db.SaveChangesAsync();

        foreach (var link in links)
        {
            await notifier.LinkStatusChangedAsync(userId, link.ToStatusEvent(presence));
        }
    }

    /// <summary>
    /// Estado completo de la cuenta: sus PCs, el enlace activo y el código pendiente de cada uno,
    /// y el enlace de la sesión que pregunta.
    /// </summary>
    public async Task<PairingStatusResponse> GetStatusAsync(Guid userId, Guid sessionId)
    {
        var now = Now;

        var devices = await db.Devices
            .Where(d => d.UserId == userId)
            .OrderBy(d => d.CreatedAt)
            .ToListAsync();
        var deviceIds = devices.Select(d => d.Id).ToList();

        var activeLinks = await db.Links
            .Include(l => l.Device)
            .Where(l => deviceIds.Contains(l.DeviceId) && l.Status == LinkStatus.Active)
            .ToListAsync();

        var pendingSessions = await db.PairingSessions
            .Where(p => deviceIds.Contains(p.DeviceId)
                && p.Status == PairingSessionStatus.Active
                && p.ExpiresAt > now)
            .ToListAsync();

        var overview = devices
            .Select(device => new DeviceOverviewDto(
                device.ToDto(presence),
                activeLinks.FirstOrDefault(l => l.DeviceId == device.Id)?.ToDto(presence),
                pendingSessions
                    .Where(p => p.DeviceId == device.Id)
                    .Select(p => new PendingPairingDto(p.Id, p.ExpiresAt))
                    .FirstOrDefault()))
            .ToList();

        var currentSessionLink = activeLinks
            .FirstOrDefault(l => l.MobileSessionId == sessionId)?
            .ToDto(presence);

        return new PairingStatusResponse(overview, currentSessionLink);
    }

    private void MarkRevoked(Link link, string reason)
    {
        link.Status = LinkStatus.Revoked;
        link.RevokedAt = Now;
        link.RevokedReason = reason;
    }

    private DateTime Now => time.GetUtcNow().UtcDateTime;
}
