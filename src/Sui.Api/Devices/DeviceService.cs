using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sui.Api.Common;
using Sui.Api.Data;
using Sui.Api.Data.Entities;
using Sui.Api.Realtime;
using Sui.Api.Security;
using Sui.Shared.Devices;

namespace Sui.Api.Devices;

public sealed class DeviceOptions
{
    public const string SectionName = "Devices";

    /// <summary>Minutos que vale el enlace "Vincular este PC" que abre el agente.</summary>
    [Range(1, 60)]
    public int ClaimTokenMinutes { get; set; } = 10;
}

/// <summary>
/// Lado API de la vinculación de un PC (docs/ARQUITECTURA.md, sección 3):
/// el agente se registra, el usuario lo vincula desde la web y el agente obtiene sus tokens.
/// </summary>
public sealed class DeviceService(
    SuiDbContext db,
    SecretHasher hasher,
    AccessTokenIssuer tokens,
    PresenceTracker presence,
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

    /// <summary>El usuario pulsa "Vincular este PC" en la web.</summary>
    public async Task<DeviceDto> ClaimAsync(Guid userId, string claimToken)
    {
        var hash = hasher.Hash(claimToken);
        var device = await db.Devices.SingleOrDefaultAsync(d => d.ClaimTokenHash == hash);

        var isClaimable = device is not null
            && device.Status == DeviceStatus.Unclaimed
            && device.ClaimTokenExpiresAt is { } expiresAt
            && expiresAt > Now;

        if (!isClaimable)
        {
            throw Errors.InvalidClaimToken();
        }

        device!.UserId = userId;
        device.Status = DeviceStatus.Active;
        device.ClaimTokenHash = null;
        device.ClaimTokenExpiresAt = null;
        audit.Record(AuditEvents.DeviceClaimed, userId, $"device={device.Id}");

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra persona usó el mismo enlace en el mismo instante.
            throw Errors.InvalidClaimToken();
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

    private DateTime Now => time.GetUtcNow().UtcDateTime;
}
