using Microsoft.Extensions.DependencyInjection;
using Sui.Api.Realtime;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace Sui.Api.Tests.TestSupport;

/// <summary>
/// Levanta la API completa en memoria (sin puertos) para las pruebas de integración.
/// Cada instancia tiene su propia base de datos SQLite en memoria y sus propias claves de prueba.
/// </summary>
public class SuiApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString = $"Data Source=sui-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
    private readonly SqliteConnection _keepAlive;

    public SuiApiFactory()
    {
        // Una base SQLite compartida en memoria existe mientras haya al menos una conexión abierta.
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();
    }

    protected virtual string EnvironmentName => "Testing";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Sui"] = _connectionString,
                ["Database:ApplyMigrationsOnStartup"] = "true",
                ["Jwt:SigningKey"] = "clave-jwt-solo-para-pruebas-de-integracion-0001",
                ["Security:HashingKey"] = "clave-hash-solo-para-pruebas-de-integracion-0002",
                ["WebApp:BaseUrl"] = "https://sui.test",
                ["WebApp:AllowedOrigins:0"] = "https://sui.test",
                // Límites altos: aquí se prueban los flujos, no el limitador general.
                ["RateLimits:AuthPerMinute"] = "1000",
                ["RateLimits:DevicesPerMinute"] = "1000",
                ["RateLimits:PairingPerMinute"] = "1000",
                ["RateLimits:AccountPerMinute"] = "1000",
                ["RateLimits:AgentPerMinute"] = "1000",
            }));
    }

    /// <summary>
    /// Ejecuta la acción con el PC marcado como conectado (sin abrir el hub) y lo desmarca al terminar.
    /// Para pruebas que piden un código pero no tratan de la presencia; las que sí, conectan el PC
    /// de verdad con HubTestClient.
    /// </summary>
    public async Task<T> WhileDeviceOnlineAsync<T>(Guid deviceId, Func<Task<T>> action)
    {
        var presence = Services.GetRequiredService<PresenceTracker>();
        presence.AddDeviceConnection(deviceId);
        try
        {
            return await action();
        }
        finally
        {
            presence.RemoveDeviceConnection(deviceId);
        }
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _keepAlive.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}

/// <summary>La misma API en entorno Development, donde están OpenAPI y Swagger UI.</summary>
public sealed class DevelopmentSuiApiFactory : SuiApiFactory
{
    protected override string EnvironmentName => "Development";
}
