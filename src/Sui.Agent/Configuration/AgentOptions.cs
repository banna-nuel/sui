using Sui.Shared.Realtime;

namespace Sui.Agent.Configuration;

/// <summary>Configuración del agente: sección "Agent" de appsettings o variables Agent__*.</summary>
public sealed class AgentOptions
{
    public const string SectionName = "Agent";

    /// <summary>Dirección base de la API. http solo se acepta hacia este mismo equipo (desarrollo).</summary>
    public string ApiBaseUrl { get; set; } = "";

    /// <summary>Nombre con el que el PC aparece en la web. Vacío: el nombre del equipo.</summary>
    public string? DeviceName { get; set; }

    /// <summary>Cuántas veces por hora puede el agente abrir el navegador para vincular el PC.</summary>
    public int MaxBrowserOpensPerHour { get; set; } = 3;

    public string ResolveDeviceName()
    {
        var name = string.IsNullOrWhiteSpace(DeviceName) ? Environment.MachineName : DeviceName.Trim();
        return name.Length <= 100 ? name : name[..100];
    }
}

/// <summary>La configuración no permite arrancar o una dirección no es segura.</summary>
public sealed class AgentConfigurationException(string message) : Exception(message);

/// <summary>Dirección de la API ya validada (termina en "/").</summary>
public sealed record ApiEndpoint(Uri BaseUri)
{
    public Uri HubUri => new(BaseUri, HubPaths.Presence.TrimStart('/'));

    public static ApiEndpoint Parse(string? value) =>
        new(SafeUrl.Parse(value, "Agent:ApiBaseUrl", asBaseAddress: true));
}

/// <summary>
/// Regla común para la dirección de la API y para la página de vinculación que se abre en el
/// navegador: URL absoluta http(s), sin usuario ni contraseña, y http solo hacia este mismo equipo.
/// Los mensajes de error nunca incluyen la URL: la de vinculación lleva un token.
/// </summary>
public static class SafeUrl
{
    public static Uri Parse(string? value, string what, bool asBaseAddress = false)
    {
        if (!Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new AgentConfigurationException($"{what} debe ser una dirección http(s) completa.");
        }

        if (uri.Scheme == Uri.UriSchemeHttp && !uri.IsLoopback)
        {
            throw new AgentConfigurationException($"{what} usa http hacia otro equipo: se requiere https.");
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new AgentConfigurationException($"{what} no debe incluir usuario ni contraseña.");
        }

        if (!asBaseAddress)
        {
            return uri;
        }

        if (!string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
        {
            throw new AgentConfigurationException($"{what} no debe incluir parámetros.");
        }

        var text = uri.GetLeftPart(UriPartial.Path);
        return new Uri(text.EndsWith('/') ? text : text + "/");
    }
}
