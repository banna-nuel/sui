namespace Sui.Api.Data.Entities;

/// <summary>Cuenta de usuario de Sui.</summary>
public sealed class User
{
    public Guid Id { get; set; }

    /// <summary>Email normalizado (sin espacios y en minúsculas). Es único.</summary>
    public required string Email { get; set; }

    /// <summary>Hash de la contraseña generado con el PasswordHasher de ASP.NET Core Identity.</summary>
    public required string PasswordHash { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<UserSession> Sessions { get; } = [];

    public List<Device> Devices { get; } = [];
}
