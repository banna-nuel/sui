using System.ComponentModel.DataAnnotations;

namespace Sui.Shared.Auth;

/// <summary>Tipo de cliente que inicia sesión. Decide cómo se entrega el refresh token.</summary>
public enum ClientType
{
    /// <summary>Dashboard web: el refresh token viaja en una cookie HttpOnly.</summary>
    Web = 1,

    /// <summary>App móvil: el refresh token viaja en el cuerpo y se guarda en SecureStorage.</summary>
    Mobile = 2,
}

public static class PasswordRules
{
    public const int MinLength = 10;
    public const int MaxLength = 128;
}

public sealed record RegisterRequest
{
    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "El email no es válido.")]
    [MaxLength(254, ErrorMessage = "El email es demasiado largo.")]
    public string Email { get; init; } = "";

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [MinLength(PasswordRules.MinLength, ErrorMessage = "La contraseña debe tener al menos 10 caracteres.")]
    [MaxLength(PasswordRules.MaxLength, ErrorMessage = "La contraseña no puede superar los 128 caracteres.")]
    public string Password { get; init; } = "";
}

public sealed record LoginRequest
{
    [Required(ErrorMessage = "El email es obligatorio.")]
    [MaxLength(254, ErrorMessage = "El email es demasiado largo.")]
    public string Email { get; init; } = "";

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [MaxLength(PasswordRules.MaxLength, ErrorMessage = "La contraseña no puede superar los 128 caracteres.")]
    public string Password { get; init; } = "";

    [EnumDataType(typeof(ClientType), ErrorMessage = "Indica el tipo de cliente: Web o Mobile.")]
    public ClientType Client { get; init; }
}

/// <summary>
/// El móvil envía el refresh token en el cuerpo. La web no envía cuerpo: el token va en la cookie.
/// </summary>
public sealed record RefreshRequest
{
    [MaxLength(256)]
    public string? RefreshToken { get; init; }
}

public sealed record LogoutRequest
{
    [MaxLength(256)]
    public string? RefreshToken { get; init; }
}

public sealed record UserDto(Guid Id, string Email, DateTime CreatedAt);

/// <summary>Quién soy: la cuenta y la sesión del token de acceso.</summary>
public sealed record MeResponse(UserDto User, Guid SessionId, ClientType Client, DateTime SessionCreatedAt);

/// <summary>
/// Respuesta de login y refresh. Para clientes web, <see cref="RefreshToken"/> es null
/// porque el token se entrega en una cookie HttpOnly.
/// </summary>
public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string? RefreshToken,
    DateTime RefreshTokenExpiresAt,
    Guid SessionId,
    UserDto User);
