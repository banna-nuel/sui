namespace Sui.Api.Auth;

/// <summary>
/// Cookie del refresh token para la web. HttpOnly: el JavaScript de la página no puede leerla,
/// así que un script inyectado (XSS) no puede robar la sesión de larga duración.
/// SameSite=Strict y la ruta /api/auth: solo viaja a los endpoints de autenticación del mismo sitio.
/// </summary>
public static class RefreshTokenCookie
{
    public const string Name = "sui_refresh";
    public const string Path = "/api/auth";

    public static void Write(HttpResponse response, string refreshToken, DateTime expiresAt) =>
        response.Cookies.Append(Name, refreshToken, CreateOptions(expiresAt));

    public static string? Read(HttpRequest request) =>
        request.Cookies.TryGetValue(Name, out var value) && !string.IsNullOrEmpty(value) ? value : null;

    public static void Delete(HttpResponse response) =>
        response.Cookies.Delete(Name, CreateOptions(expiresAt: null));

    private static CookieOptions CreateOptions(DateTime? expiresAt) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expiresAt,
        IsEssential = true,
    };
}
