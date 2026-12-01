using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sui.Api.Common;
using Sui.Api.Data;
using Sui.Api.Data.Entities;
using Sui.Api.Realtime;
using Sui.Api.Security;
using Sui.Shared.Devices;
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

        var claimUrl = $"{webAppOptions.Value.BaseUrl.TrimEnd('/')}/vincular?d={claimToken}";
        return new RegisterDeviceResponse(device.Id, secret, claimToken, claimUrl, claimExpiresAt);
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

        if (device is null || !hasher.Matches(request.DeviceSecret, device.SecretHash))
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
        var device = await db.Devices.SingleOrDefaultAsync(d => d.Id == deviceId && d.UserId == userId)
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
