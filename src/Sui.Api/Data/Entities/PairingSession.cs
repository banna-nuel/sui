namespace Sui.Api.Data.Entities;

public enum PairingSessionStatus
{
    /// <summary>El código se puede canjear (si no expiró).</summary>
    Active = 1,

    /// <summary>El código ya se canjeó. Es de un solo uso.</summary>
    Used = 2,

    /// <summary>El usuario generó otro código para el mismo PC y este quedó invalidado.</summary>
    Replaced = 3,
}

/// <summary>Código de emparejamiento generado desde la web para un PC.</summary>
public sealed class PairingSession
{
    public Guid Id { get; set; }

    public Guid DeviceId { get; set; }

    public Device Device { get; set; } = null!;

    /// <summary>Hash HMAC del código. El código en claro nunca se guarda.</summary>
    public required string CodeHash { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Es token de concurrencia: si dos celulares canjean el mismo código a la vez,
    /// solo uno lo logra.
    /// </summary>
    public PairingSessionStatus Status { get; set; }

    public DateTime? UsedAt { get; set; }
}
