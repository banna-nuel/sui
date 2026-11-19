using System.ComponentModel.DataAnnotations;

namespace Sui.Api.Common;

/// <summary>Datos del dashboard web: su dirección (para los enlaces) y los orígenes permitidos por CORS.</summary>
public sealed class WebAppOptions
{
    public const string SectionName = "WebApp";

    /// <summary>Dirección pública de la web, por ejemplo https://sui.ejemplo.com. Sin barra final.</summary>
    [Required(ErrorMessage = "Falta WebApp:BaseUrl (dirección de la web de Sui).")]
    [Url(ErrorMessage = "WebApp:BaseUrl debe ser una URL completa.")]
    public string BaseUrl { get; set; } = "";

    /// <summary>Orígenes que pueden llamar a la API desde el navegador (CORS).</summary>
    public string[] AllowedOrigins { get; set; } = [];
}
