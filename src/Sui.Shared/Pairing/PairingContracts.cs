using System.ComponentModel.DataAnnotations;
using Sui.Shared.Devices;

namespace Sui.Shared.Pairing;

/// <summary>Estado del enlace entre un celular y un PC.</summary>
public enum LinkStatus
{
    Active = 1,
    Revoked = 2,
}

public sealed record CreatePairingSessionRequest
{
    [Required(ErrorMessage = "Falta el identificador del PC.")]
    public Guid DeviceId { get; init; }
}

/// <summary>
/// Código de emparejamiento recién generado. Solo se devuelve en claro esta vez;
/// la API guarda únicamente su hash.
/// </summary>
/// <param name="Code">Código agrupado para mostrar: XXXX-XXXX.</param>
/// <param name="QrPayload">Contenido del QR: enlace profundo sui://pair?c=XXXXXXXX.</param>
/// <param name="FallbackUrl">Equivalente https del enlace profundo.</param>
public sealed record PairingSessionResponse(
    Guid SessionId,
    string Code,
    string QrPayload,
    string FallbackUrl,
    DateTime ExpiresAt);

public sealed record RedeemPairingCodeRequest
{
    [Required(ErrorMessage = "Escribe el código de emparejamiento.")]
    [MaxLength(32, ErrorMessage = "El código no es válido.")]
    public string Code { get; init; } = "";
}

public sealed record LinkDto(
    Guid Id,
    Guid DeviceId,
    string DeviceName,
    LinkStatus Status,
    bool DeviceOnline,
    bool MobileConnected,
    DateTime CreatedAt,
    DateTime? RevokedAt);

public sealed record PendingPairingDto(Guid SessionId, DateTime ExpiresAt);

public sealed record DisconnectAllResponse(int RevokedLinks);

public sealed record DeviceOverviewDto(
    DeviceDto Device,
    LinkDto? ActiveLink,
    PendingPairingDto? PendingPairing);

/// <summary>
/// Estado completo para web y móvil. <see cref="CurrentSessionLink"/> es el enlace activo
/// de la sesión que consulta (útil para el móvil).
/// </summary>
public sealed record PairingStatusResponse(
    IReadOnlyList<DeviceOverviewDto> Devices,
    LinkDto? CurrentSessionLink);
