using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Sui.Api.Setup;

/// <summary>
/// Documento OpenAPI en /openapi/v1.json y Swagger UI en /swagger. Solo en desarrollo.
/// </summary>
public static class OpenApiSetup
{
    public static IServiceCollection AddSuiOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());
        return services;
    }

    public static WebApplication MapSuiOpenApi(this WebApplication app)
    {
        app.MapOpenApi();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "Sui API v1");
            options.DocumentTitle = "Sui API";
        });

        return app;
    }
}

/// <summary>
/// Declara el esquema "Bearer" para que Swagger UI muestre el botón "Authorize"
/// y se puedan probar los endpoints protegidos pegando el token de acceso.
/// </summary>
internal sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    private const string SchemeName = "Bearer";

    public Task TransformAsync(
        OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Token de acceso. Se obtiene con POST /api/auth/login.",
        };

        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(SchemeName, document)] = [],
        });

        return Task.CompletedTask;
    }
}
