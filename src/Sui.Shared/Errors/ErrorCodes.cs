namespace Sui.Shared.Errors;

/// <summary>
/// Códigos estables que la API incluye en la propiedad "code" de cada ProblemDetails.
/// Los clientes deciden qué mostrar según el código, no según el texto.
/// </summary>
public static class ErrorCodes
{
    public const string ValidationFailed = "validation_failed";
    public const string RateLimited = "rate_limited";
    public const string Unexpected = "unexpected_error";

    public const string AuthEmailTaken = "auth.email_taken";
    public const string AuthInvalidCredentials = "auth.invalid_credentials";
    public const string AuthInvalidRefreshToken = "auth.invalid_refresh_token";
    public const string AuthSessionRevoked = "auth.session_revoked";

    public const string DeviceInvalidClaimToken = "device.invalid_claim_token";
    public const string DeviceInvalidCredentials = "device.invalid_credentials";
    public const string DeviceNotFound = "device.not_found";
    public const string DeviceNotActive = "device.not_active";
    public const string DevicePaused = "device.paused";
    public const string DeviceClaimTokenExpired = "device.claim_token_expired";
    public const string DeviceAlreadyClaimed = "device.already_claimed";
    public const string DeviceOffline = "device.offline";

    public const string PairingInvalidCode = "pairing.invalid_code";
    public const string PairingTooManyAttempts = "pairing.too_many_attempts";
    public const string PairingMobileOnly = "pairing.mobile_only";

    public const string LinkNotFound = "link.not_found";
}
