using System.ComponentModel.DataAnnotations;

namespace Sui.Api.Security;

/// <summary>
/// Configuración de los tokens de acceso (JWT).
/// <see cref="SigningKey"/> es secreta: en desarrollo va en los secretos de usuario
/// y en producción en una variable de entorno. Nunca en appsettings.json.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; set; } = "sui-api";

    [Required]
    public string Audience { get; set; } = "sui-clients";

    [Required(ErrorMessage = "Falta Jwt:SigningKey. En desarrollo se configura en los secretos de usuario (ver docs/COMO-EJECUTAR.md).")]
    [MinLength(32, ErrorMessage = "Jwt:SigningKey debe tener al menos 32 caracteres.")]
    public string SigningKey { get; set; } = "";

    [Range(1, 60)]
    public int AccessTokenMinutes { get; set; } = 15;

    [Range(1, 365)]
    public int RefreshTokenDays { get; set; } = 30;

    /// <summary>
    /// Segundos durante los que reusar el refresh token inmediatamente anterior se trata como un
    /// reintento de red y no como un robo (ver AuthService.RefreshAsync).
    /// </summary>
    [Range(0, 120)]
    public int RefreshReuseLeewaySeconds { get; set; } = 10;
}

/// <summary>
/// Clave para calcular los hashes HMAC de secretos, tokens y códigos de emparejamiento.
/// Con la clave fuera de la base de datos, un volcado de la base no permite adivinar
/// los códigos de 8 caracteres por fuerza bruta.
/// </summary>
public sealed class SecurityOptions
{
    public const string SectionName = "Security";

    [Required(ErrorMessage = "Falta Security:HashingKey. En desarrollo se configura en los secretos de usuario (ver docs/COMO-EJECUTAR.md).")]
    [MinLength(32, ErrorMessage = "Security:HashingKey debe tener al menos 32 caracteres.")]
    public string HashingKey { get; set; } = "";
}
