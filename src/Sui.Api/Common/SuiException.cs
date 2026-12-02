using Sui.Shared.Errors;

namespace Sui.Api.Common;

/// <summary>
/// Error esperado del dominio (credenciales incorrectas, código inválido, etc.).
/// <see cref="SuiExceptionHandler"/> lo convierte en una respuesta ProblemDetails.
/// </summary>
public sealed class SuiException(int statusCode, string code, string title) : Exception(title)
{
    public int StatusCode { get; } = statusCode;

    /// <summary>Código estable para los clientes (ver <see cref="ErrorCodes"/>).</summary>
    public string Code { get; } = code;

    /// <summary>Mensaje en español apto para mostrar al usuario.</summary>
    public string Title { get; } = title;

    /// <summary>Si se indica, se envía en el header Retry-After.</summary>
    public TimeSpan? RetryAfter { get; init; }
}

/// <summary>Catálogo de errores esperados. Un solo lugar para los textos y los códigos.</summary>
public static class Errors
{
    public static SuiException EmailTaken() =>
        new(StatusCodes.Status409Conflict, ErrorCodes.AuthEmailTaken, "Ese email ya está registrado.");

    public static SuiException InvalidCredentials() =>
        new(StatusCodes.Status401Unauthorized, ErrorCodes.AuthInvalidCredentials, "Email o contraseña incorrectos.");

    public static SuiException InvalidRefreshToken() =>
        new(StatusCodes.Status401Unauthorized, ErrorCodes.AuthInvalidRefreshToken, "La sesión expiró. Inicia sesión de nuevo.");

    public static SuiException SessionRevoked() =>
        new(StatusCodes.Status401Unauthorized, ErrorCodes.AuthSessionRevoked, "La sesión ya no es válida. Inicia sesión de nuevo.");

    public static SuiException InvalidClaimToken() =>
        new(StatusCodes.Status400BadRequest, ErrorCodes.DeviceInvalidClaimToken, "El enlace para vincular el PC no es válido o expiró.");

    public static SuiException InvalidDeviceCredentials() =>
        new(StatusCodes.Status401Unauthorized, ErrorCodes.DeviceInvalidCredentials, "Las credenciales del PC no son válidas.");

    public static SuiException DeviceNotFound() =>
        new(StatusCodes.Status404NotFound, ErrorCodes.DeviceNotFound, "No se encontró el PC.");

    public static SuiException DeviceNotActive() =>
        new(StatusCodes.Status409Conflict, ErrorCodes.DeviceNotActive, "El PC no está activo.");

    public static SuiException DevicePaused() =>
        new(StatusCodes.Status409Conflict, ErrorCodes.DevicePaused, "El agente del PC está en pausa. Reanúdalo para emparejar un celular.");

    public static SuiException DeviceOffline() =>
        new(StatusCodes.Status409Conflict, ErrorCodes.DeviceOffline, "Tu PC está sin conexión. Abre el agente de Sui para continuar.");

    public static SuiException ClaimTokenExpired() =>
        new(StatusCodes.Status400BadRequest, ErrorCodes.DeviceClaimTokenExpired, "El enlace para vincular el PC venció. Vuelve a abrirlo desde el PC.");

    public static SuiException DeviceAlreadyClaimed() =>
        new(StatusCodes.Status409Conflict, ErrorCodes.DeviceAlreadyClaimed, "Este enlace ya se usó: el PC ya está vinculado.");

    public static SuiException InvalidPairingCode() =>
        new(StatusCodes.Status400BadRequest, ErrorCodes.PairingInvalidCode, "Código inválido o expirado.");

    public static SuiException TooManyPairingAttempts(TimeSpan retryAfter) =>
        new(StatusCodes.Status429TooManyRequests, ErrorCodes.PairingTooManyAttempts, "Demasiados intentos fallidos. Espera unos minutos.")
        {
            RetryAfter = retryAfter,
        };

    public static SuiException MobileOnly() =>
        new(StatusCodes.Status403Forbidden, ErrorCodes.PairingMobileOnly, "Solo la app móvil puede canjear un código de emparejamiento.");

    public static SuiException LinkNotFound() =>
        new(StatusCodes.Status404NotFound, ErrorCodes.LinkNotFound, "No se encontró el enlace.");
}
