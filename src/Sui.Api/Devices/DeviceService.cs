using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sui.Api.Common;
using Sui.Api.Data;
using Sui.Api.Data.Entities;
using Sui.Api.Realtime;
using Sui.Api.Security;
using Sui.Shared.Devices;
using Sui.Shared.Pairing;
using Sui.Shared.Realtime;

namespace Sui.Api.Devices;

public sealed class DeviceOptions
{
    public const string SectionName = "Devices";

    /// <summary>Minutos que vale el enlace "Vincular este PC" que abre el agente.</summary>
    [Range(1, 60)]
    public int ClaimTokenMinutes { get; set; } = 10;
}

/// <summary>
/// PCs de la cuenta: registro del agente, vinculación desde la web (docs/ARQUITECTURA.md,
/// sección 3), token del agente y pausa o reanudación.
/// </summary>
public sealed class DeviceService(
    SuiDbContext db,
    SecretHasher hasher,
    AccessTokenIssuer tokens,
    PresenceTracker presence,
    IPresenceNotifier notifier,
    AuditTrail audit,
    TimeProvider time,
    IOptions<DeviceOptions> deviceOptions,
    IOptions<WebAppOptions> webAppOptions)
{
    /// <summary>
    /// El agente se registra en su primer arranque. Recibe su secreto (solo esta vez) y un
    /// token de vinculación de un solo uso para abrir la web en el navegador.
    /// </summary>
    public async Task<RegisterDeviceResponse> RegisterAsync(RegisterDeviceRequest request)
    {
        var secret = RandomTokens.Create();
        var claimToken = RandomTokens.Create();
        var now = Now;
        var claimExpiresAt = now.AddMinutes(deviceOptions.Value.ClaimTokenMinutes);

        var device = new Device
        {
            Id = Guid.CreateVersion7(),
            Name = request.Name.Trim(),
            SecretHash = hasher.Hash(secret),
            ClaimTokenHash = hasher.Hash(claimToken),
            ClaimTokenExpiresAt = claimExpiresAt,
            Status = DeviceStatus.Unclaimed,
            CreatedAt = now,
        };

        db.Devices.Add(device);
        audit.Record(AuditEvents.DeviceRegistered, userId: null, $"device={device.Id}");
        await db.SaveChangesAsync();

        return new RegisterDeviceResponse(device.Id, secret, claimToken, BuildClaimUrl(claimToken), claimExpiresAt);
    }

    /// <summary>Nombre del PC del enlace de vinculación, para mostrarlo antes de pulsar el botón. No lo consume.</summary>
    public async Task<ClaimInfoResponse> GetClaimInfoAsync(string claimToken)
    {
        var device = await FindClaimableDeviceAsync(claimToken);
        return new ClaimInfoResponse(device.Name, device.ClaimTokenExpiresAt!.Value);
    }

    /// <summary>El usuario pulsa "Vincular este PC" en la web.</summary>
    public async Task<DeviceDto> ClaimAsync(Guid userId, string claimToken)
    {
        var device = await FindClaimableDeviceAsync(claimToken);

        // El hash del token se conserva: así un segundo uso se reconoce como "ya usado".
        device.UserId = userId;
        device.Status = DeviceStatus.Active;
        device.ClaimTokenExpiresAt = null;
        audit.Record(AuditEvents.DeviceClaimed, userId, $"device={device.Id}");

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra persona usó el mismo enlace en el mismo instante.
            throw Errors.DeviceAlreadyClaimed();
        }

        return device.ToDto(presence);
    }

    /// <summary>El agente cambia su id y su secreto por un token de acceso de vida corta.</summary>
    public async Task<DeviceTokenResponse> IssueTokenAsync(DeviceTokenRequest request)
    {
        var device = await db.Devices.SingleOrDefaultAsync(d => d.Id == request.DeviceId);

        if (device is null || device.Status == DeviceStatus.Removed || !hasher.Matches(request.DeviceSecret, device.SecretHash))
        {
            audit.Record(AuditEvents.DeviceAuthFailed, device?.UserId, $"device={request.DeviceId}");
            await db.SaveChangesAsync();
            throw Errors.InvalidDeviceCredentials();
        }

        var token = tokens.ForDevice(device.Id);
        return new DeviceTokenResponse(token.Value, token.ExpiresAt);
    }

    /// <summary>
    /// Pausa el agente. Mientras está en pausa no se pueden generar ni canjear códigos y,
    /// a partir de la Fase 5, el PC no aceptará órdenes. El enlace activo se mantiene.
    /// Repetirlo no da error.
    /// </summary>
    public Task<DeviceDto> PauseAsync(Guid userId, Guid deviceId) =>
        ChangeStatusAsync(userId, deviceId, DeviceStatus.Paused);

    /// <summary>Reanuda un agente en pausa. Repetirlo no da error.</summary>
    public Task<DeviceDto> ResumeAsync(Guid userId, Guid deviceId) =>
        ChangeStatusAsync(userId, deviceId, DeviceStatus.Active);

    private async Task<DeviceDto> ChangeStatusAsync(Guid userId, Guid deviceId, DeviceStatus newStatus)
    {
        var device = await db.Devices.SingleOrDefaultAsync(d =>
                d.Id == deviceId && d.UserId == userId && d.Status != DeviceStatus.Removed)
            ?? throw Errors.DeviceNotFound();

        if (device.Status == newStatus)
        {
            return device.ToDto(presence);
        }

        device.Status = newStatus;

        if (newStatus == DeviceStatus.Paused)
        {
            await InvalidatePendingCodesAsync(deviceId);
        }

        var auditEvent = newStatus == DeviceStatus.Paused ? AuditEvents.DevicePaused : AuditEvents.DeviceResumed;
        audit.Record(auditEvent, userId, $"device={deviceId}");
        await db.SaveChangesAsync();

        await notifier.DeviceStatusChangedAsync(userId, new DeviceStatusEvent(deviceId, newStatus));
        return device.ToDto(presence);
    }

    /// <summary>Lo que el agente sabe de sí mismo: si está vinculado, su estado y su token de vinculación.</summary>
    public async Task<DeviceSelfResponse> GetSelfAsync(Guid deviceId)
    {
        var device = await FindUsableDeviceAsync(deviceId);

        var claimToken = device.Status != DeviceStatus.Unclaimed
            ? ClaimTokenState.None
            : device.ClaimTokenExpiresAt is { } expiresAt && expiresAt > Now
                ? ClaimTokenState.Pending
                : ClaimTokenState.Expired;

        return new DeviceSelfResponse(
            device.Id,
            device.Name,
            IsClaimed: device.UserId is not null,
            device.Status,
            claimToken,
            claimToken == ClaimTokenState.None ? null : device.ClaimTokenExpiresAt);
    }

    /// <summary>Token de vinculación nuevo (el anterior deja de servir). Solo para un PC sin vincular.</summary>
    public async Task<ClaimTokenResponse> RenewClaimTokenAsync(Guid deviceId)
    {
        var device = await FindUsableDeviceAsync(deviceId);
        if (device.Status != DeviceStatus.Unclaimed)
        {
            throw Errors.DeviceAlreadyClaimed();
        }

        var claimToken = RandomTokens.Create();
        var expiresAt = Now.AddMinutes(deviceOptions.Value.ClaimTokenMinutes);
        device.ClaimTokenHash = hasher.Hash(claimToken);
        device.ClaimTokenExpiresAt = expiresAt;
        audit.Record(AuditEvents.ClaimTokenRenewed, userId: null, $"device={device.Id}");
        await db.SaveChangesAsync();

        return new ClaimTokenResponse(claimToken, BuildClaimUrl(claimToken), expiresAt);
    }

    /// <summary>
    /// Desvincula el PC de la cuenta. Se marca como eliminado (no se borra: se conserva su historial),
    /// se revocan sus enlaces y sus códigos, su secreto deja de servir y se avisa por el hub.
    /// El agente, al enterarse (o al recibir 401), vuelve a registrarse desde cero.
    /// </summary>
    public async Task RemoveAsync(Guid userId, Guid deviceId)
    {
        var device = await db.Devices.SingleOrDefaultAsync(d =>
                d.Id == deviceId && d.UserId == userId && d.Status != DeviceStatus.Removed)
            ?? throw Errors.DeviceNotFound();

        var now = Now;
        device.Status = DeviceStatus.Removed;
        device.SecretHash = hasher.Hash(RandomTokens.Create());
        device.ClaimTokenHash = null;
        device.ClaimTokenExpiresAt = null;
        await InvalidatePendingCodesAsync(deviceId);

        var links = await db.Links
            .Where(l => l.DeviceId == deviceId && l.Status == LinkStatus.Active)
            .ToListAsync();
        foreach (var link in links)
        {
            link.Status = LinkStatus.Revoked;
            link.RevokedAt = now;
            link.RevokedReason = "device_removed";
        }

        audit.Record(AuditEvents.DeviceRemoved, userId, $"device={deviceId}");
        await db.SaveChangesAsync();

        foreach (var link in links)
        {
            await notifier.LinkStatusChangedAsync(userId, link.ToStatusEvent(presence));
        }

        await notifier.DeviceRemovedAsync(userId, new DeviceRemovedEvent(deviceId));
    }

    /// <summary>Un PC desvinculado ya no tiene credenciales válidas.</summary>
    private async Task<Device> FindUsableDeviceAsync(Guid deviceId) =>
        await db.Devices.SingleOrDefaultAsync(d => d.Id == deviceId && d.Status != DeviceStatus.Removed)
        ?? throw Errors.InvalidDeviceCredentials();

    private string BuildClaimUrl(string claimToken) =>
        $"{webAppOptions.Value.BaseUrl.TrimEnd('/')}/vincular?d={claimToken}";

    /// <summary>Un código generado antes de pausar ya no sirve.</summary>
    private async Task InvalidatePendingCodesAsync(Guid deviceId)
    {
        var pending = await db.PairingSessions
            .Where(p => p.DeviceId == deviceId && p.Status == PairingSessionStatus.Active)
            .ToListAsync();

        foreach (var session in pending)
        {
            session.Status = PairingSessionStatus.Replaced;
        }
    }

    /// <summary>
    /// Busca el PC del token de vinculación y explica por qué no se puede vincular:
    /// token desconocido, ya usado o vencido.
    /// </summary>
    private async Task<Device> FindClaimableDeviceAsync(string claimToken)
    {
        var hash = hasher.Hash(claimToken);
        var device = await db.Devices.SingleOrDefaultAsync(d => d.ClaimTokenHash == hash)
            ?? throw Errors.InvalidClaimToken();

        if (device.Status != DeviceStatus.Unclaimed)
        {
            throw Errors.DeviceAlreadyClaimed();
        }

        if (device.ClaimTokenExpiresAt is not { } expiresAt || expiresAt <= Now)
        {
            throw Errors.ClaimTokenExpired();
        }

        return device;
    }

    private DateTime Now => time.GetUtcNow().UtcDateTime;
}
