using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sui.Api.Common;
using Sui.Api.Data;
using Sui.Api.Data.Entities;
using Sui.Api.Realtime;
using Sui.Api.Security;
using Sui.Shared.Auth;
using Sui.Shared.Devices;
using Sui.Shared.Pairing;

namespace Sui.Api.Pairing;

public sealed class PairingOptions
{
    public const string SectionName = "Pairing";

    [Range(1, 60)]
    public int CodeLifetimeMinutes { get; set; } = 5;

    [Range(1, 100)]
    public int MaxFailedAttempts { get; set; } = 5;

    [Range(1, 1440)]
    public int FailedAttemptWindowMinutes { get; set; } = 15;
}

/// <summary>Quién hace la petición: se arma desde el token de acceso y la conexión.</summary>
public sealed record PairingCaller(Guid UserId, Guid SessionId, ClientType ClientType, string? IpAddress)
{
    public static PairingCaller From(HttpContext httpContext) =>
        new(
            httpContext.User.GetUserId(),
            httpContext.User.GetSessionId(),
            httpContext.User.GetClientType(),
            httpContext.GetClientIp());
}

/// <summary>
/// Genera códigos de emparejamiento (desde la web) y los canjea (desde el celular).
/// Reglas: el código vale pocos minutos, es de un solo uso, generar otro invalida el anterior
/// y los intentos fallidos están limitados por usuario y por IP.
/// </summary>
public sealed class PairingService(
    SuiDbContext db,
    SecretHasher hasher,
    FailedAttemptTracker failedAttempts,
    PresenceTracker presence,
    IPresenceNotifier notifier,
    AuditTrail audit,
    TimeProvider time,
    IOptions<PairingOptions> pairingOptions,
    IOptions<WebAppOptions> webAppOptions)
{
    public async Task<PairingSessionResponse> CreateSessionAsync(Guid userId, Guid deviceId)
    {
        var device = await db.Devices.SingleOrDefaultAsync(d =>
                d.Id == deviceId && d.UserId == userId && d.Status != DeviceStatus.Removed)
            ?? throw Errors.DeviceNotFound();

        if (device.Status == DeviceStatus.Paused)
        {
            throw Errors.DevicePaused();
        }

        if (device.Status != DeviceStatus.Active)
        {
            throw Errors.DeviceNotActive();
        }

        // Sin el agente conectado no hay con quién emparejar: el código vencería sin servir.
        if (!presence.IsDeviceOnline(deviceId))
        {
            throw Errors.DeviceOffline();
        }

        await ReplaceActiveSessionsAsync(deviceId);

        var code = await GenerateUnusedCodeAsync();
        var now = Now;
        var session = new PairingSession
        {
            Id = Guid.CreateVersion7(),
            DeviceId = deviceId,
            CodeHash = hasher.Hash(code),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(pairingOptions.Value.CodeLifetimeMinutes),
            Status = PairingSessionStatus.Active,
        };

        db.PairingSessions.Add(session);
        audit.Record(AuditEvents.PairingCodeCreated, userId, $"device={deviceId}");
        await db.SaveChangesAsync();

        return new PairingSessionResponse(
            session.Id,
            PairingCode.Format(code),
            PairingCode.ToDeepLink(code),
            $"{webAppOptions.Value.BaseUrl.TrimEnd('/')}/emparejar?c={code}",
            session.ExpiresAt);
    }

    public async Task<LinkDto> RedeemAsync(PairingCaller caller, string rawCode)
    {
        if (caller.ClientType != ClientType.Mobile)
        {
            throw Errors.MobileOnly();
        }

        await EnsureSessionIsActiveAsync(caller);

        var attemptKeys = GetAttemptKeys(caller);
        await ThrowIfLockedOutAsync(caller, attemptKeys);

        var session = PairingCode.TryNormalize(rawCode, out var code)
            ? await FindRedeemableSessionAsync(caller.UserId, code)
            : null;

        if (session is null)
        {
            await RegisterFailureAsync(caller, attemptKeys);
            throw Errors.InvalidPairingCode();
        }

        var now = Now;
        session.Status = PairingSessionStatus.Used;
        session.UsedAt = now;

        var replacedLinks = await RevokeConflictingLinksAsync(session.DeviceId, caller.SessionId, now);

        var link = new Link
        {
            Id = Guid.CreateVersion7(),
            DeviceId = session.DeviceId,
            Device = session.Device,
            MobileSessionId = caller.SessionId,
            Status = LinkStatus.Active,
            CreatedAt = now,
        };
        db.Links.Add(link);
        audit.Record(AuditEvents.PairingRedeemed, caller.UserId, $"device={session.DeviceId} link={link.Id}");

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otro celular canjeó el mismo código en el mismo instante: solo uno gana.
            throw Errors.InvalidPairingCode();
        }

        foreach (var replaced in replacedLinks)
        {
            await notifier.LinkStatusChangedAsync(caller.UserId, replaced.ToStatusEvent(presence));
        }

        await notifier.LinkStatusChangedAsync(caller.UserId, link.ToStatusEvent(presence));

        return link.ToDto(presence);
    }

    /// <summary>Generar un código nuevo invalida los anteriores del mismo PC.</summary>
    private async Task ReplaceActiveSessionsAsync(Guid deviceId)
    {
        var activeSessions = await db.PairingSessions
            .Where(p => p.DeviceId == deviceId && p.Status == PairingSessionStatus.Active)
            .ToListAsync();

        foreach (var session in activeSessions)
        {
            session.Status = PairingSessionStatus.Replaced;
        }
    }

    /// <summary>Evita, por si acaso, repetir un código que todavía está vigente.</summary>
    private async Task<string> GenerateUnusedCodeAsync()
    {
        const int maxTries = 5;
        var now = Now;

        for (var attempt = 0; attempt < maxTries; attempt++)
        {
            var code = PairingCode.Generate();
            var hash = hasher.Hash(code);
            var inUse = await db.PairingSessions.AnyAsync(p =>
                p.CodeHash == hash && p.Status == PairingSessionStatus.Active && p.ExpiresAt > now);

            if (!inUse)
            {
                return code;
            }
        }

        throw new InvalidOperationException("No se pudo generar un código de emparejamiento libre.");
    }

    /// <summary>
    /// Un código solo sirve si está activo, no expiró y es de un PC activo (no en pausa)
    /// del mismo usuario. El código de otra cuenta se trata igual que uno inexistente.
    /// </summary>
    private async Task<PairingSession?> FindRedeemableSessionAsync(Guid userId, string code)
    {
        var hash = hasher.Hash(code);
        var now = Now;

        return await db.PairingSessions
            .Include(p => p.Device)
            .Where(p => p.CodeHash == hash
                && p.Status == PairingSessionStatus.Active
                && p.ExpiresAt > now
                && p.Device.UserId == userId
                && p.Device.Status == DeviceStatus.Active)
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// En la v1 un PC tiene un solo celular enlazado y un celular un solo PC:
    /// el enlace nuevo revoca los anteriores de ese PC y de esa sesión móvil.
    /// </summary>
    private async Task<List<Link>> RevokeConflictingLinksAsync(Guid deviceId, Guid mobileSessionId, DateTime now)
    {
        var links = await db.Links
            .Where(l => l.Status == LinkStatus.Active
                && (l.DeviceId == deviceId || l.MobileSessionId == mobileSessionId))
            .ToListAsync();

        foreach (var link in links)
        {
            link.Status = LinkStatus.Revoked;
            link.RevokedAt = now;
            link.RevokedReason = "replaced";
        }

        return links;
    }

    private async Task EnsureSessionIsActiveAsync(PairingCaller caller)
    {
        var isActive = await db.UserSessions.AnyAsync(s =>
            s.Id == caller.SessionId && s.UserId == caller.UserId && s.RevokedAt == null);

        if (!isActive)
        {
            throw Errors.SessionRevoked();
        }
    }

    private static List<string> GetAttemptKeys(PairingCaller caller)
    {
        var keys = new List<string> { $"user:{caller.UserId}" };
        if (caller.IpAddress is not null)
        {
            keys.Add($"ip:{caller.IpAddress}");
        }

        return keys;
    }

    private async Task ThrowIfLockedOutAsync(PairingCaller caller, List<string> attemptKeys)
    {
        var remaining = attemptKeys.Select(failedAttempts.GetLockoutRemaining).Max();
        if (remaining is not { } retryAfter)
        {
            return;
        }

        audit.Record(AuditEvents.PairingLockedOut, caller.UserId);
        await db.SaveChangesAsync();
        throw Errors.TooManyPairingAttempts(retryAfter);
    }

    private async Task RegisterFailureAsync(PairingCaller caller, List<string> attemptKeys)
    {
        foreach (var key in attemptKeys)
        {
            failedAttempts.RegisterFailure(key);
        }

        audit.Record(AuditEvents.PairingRedeemFailed, caller.UserId);
        await db.SaveChangesAsync();
    }

    private DateTime Now => time.GetUtcNow().UtcDateTime;
}
