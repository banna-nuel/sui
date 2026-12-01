using System.ComponentModel.DataAnnotations;

namespace Sui.Shared.Devices;

/// <summary>Ciclo de vida de un PC registrado.</summary>
public enum DeviceStatus
{
    /// <summary>El agente se registró pero todavía nadie lo vinculó a una cuenta.</summary>
    Unclaimed = 1,

    /// <summary>Vinculado a una cuenta y operativo.</summary>
    Active = 2,

    /// <summary>Vinculado, pero el usuario pausó el agente.</summary>
    Paused = 3,

    /// <summary>El usuario lo desvinculó. Sus credenciales ya no sirven; el agente debe registrarse de nuevo.</summary>
    Removed = 4,
}

/// <summary>Estado del token de vinculación de un PC todavía sin vincular.</summary>
public enum ClaimTokenState
{
    /// <summary>No hay token (el PC ya está vinculado).</summary>
    None = 1,

    /// <summary>Hay un token vigente: el usuario puede vincular el PC.</summary>
    Pending = 2,

    /// <summary>El token venció: hay que pedir uno nuevo.</summary>
    Expired = 3,
}

/// <summary>Lo que el agente sabe de sí mismo. Nunca incluye secretos ni datos de la cuenta.</summary>
public sealed record DeviceSelfResponse(
    Guid DeviceId,
    string Name,
    bool IsClaimed,
    DeviceStatus Status,
    ClaimTokenState ClaimToken,
    DateTime? ClaimTokenExpiresAt);

/// <summary>Token de vinculación nuevo para un PC todavía sin vincular.</summary>
public sealed record ClaimTokenResponse(string ClaimToken, string ClaimUrl, DateTime ExpiresAt);

public sealed record RegisterDeviceRequest
{
    [Required(ErrorMessage = "El nombre del PC es obligatorio.")]
    [MaxLength(100, ErrorMessage = "El nombre del PC no puede superar los 100 caracteres.")]
    public string Name { get; init; } = "";
}

/// <summary>
/// Respuesta al registro del agente. <see cref="DeviceSecret"/> solo se entrega esta vez:
/// el agente debe guardarlo cifrado (DPAPI). La API solo guarda su hash.
/// </summary>
public sealed record RegisterDeviceResponse(
    Guid DeviceId,
    string DeviceSecret,
    string ClaimToken,
    string ClaimUrl,
    DateTime ClaimExpiresAt);

public sealed record ClaimDeviceRequest
{
    [Required(ErrorMessage = "Falta el token de vinculación.")]
    [MaxLength(256)]
    public string ClaimToken { get; init; } = "";
}

public sealed record DeviceTokenRequest
{
    [Required(ErrorMessage = "Falta el identificador del PC.")]
    public Guid DeviceId { get; init; }

    [Required(ErrorMessage = "Falta el secreto del PC.")]
    [MaxLength(256)]
    public string DeviceSecret { get; init; } = "";
}

public sealed record DeviceTokenResponse(string AccessToken, DateTime ExpiresAt);

/// <summary>Lo que muestra la página /vincular antes de pulsar el botón. No consume el token.</summary>
public sealed record ClaimInfoResponse(string DeviceName, DateTime ExpiresAt);

public sealed record DeviceDto(
    Guid Id,
    string Name,
    DeviceStatus Status,
    bool IsOnline,
    DateTime? LastSeenAt,
    DateTime CreatedAt);
