using Sui.Shared.Devices;

namespace Sui.Api.Data.Entities;

/// <summary>Un PC con el agente de Sui instalado.</summary>
public sealed class Device
{
    public Guid Id { get; set; }

    /// <summary>Dueño del PC. Null hasta que alguien lo vincula desde la web.</summary>
    public Guid? UserId { get; set; }

    public User? User { get; set; }

    public required string Name { get; set; }

    /// <summary>Hash HMAC del secreto del dispositivo. El secreto en claro solo lo tiene el agente.</summary>
    public required string SecretHash { get; set; }

    /// <summary>Hash del token de vinculación de un solo uso. Null cuando ya se usó.</summary>
    public string? ClaimTokenHash { get; set; }

    public DateTime? ClaimTokenExpiresAt { get; set; }

    public DeviceStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>Última vez que el agente se conectó o desconectó del hub.</summary>
    public DateTime? LastSeenAt { get; set; }
}
