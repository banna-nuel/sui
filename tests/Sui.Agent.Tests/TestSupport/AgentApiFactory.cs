using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace Sui.Agent.Tests.TestSupport;

/// <summary>La API completa en memoria (sin puertos) con su propia base SQLite y claves de prueba.</summary>
public sealed class AgentApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString = $"Data Source=sui-agent-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
    private readonly SqliteConnection _keepAlive;

    public AgentApiFactory()
    {
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Sui"] = _connectionString,
                ["Database:ApplyMigrationsOnStartup"] = "true",
                ["Jwt:SigningKey"] = "clave-jwt-solo-para-pruebas-del-agente-00000001",
                ["Security:HashingKey"] = "clave-hash-solo-para-pruebas-del-agente-0000002",
                ["WebApp:BaseUrl"] = "https://sui.test",
                ["WebApp:AllowedOrigins:0"] = "https://sui.test",
                ["RateLimits:AuthPerMinute"] = "1000",
                ["RateLimits:DevicesPerMinute"] = "1000",
                ["RateLimits:PairingPerMinute"] = "1000",
                ["RateLimits:AccountPerMinute"] = "1000",
                ["RateLimits:AgentPerMinute"] = "1000",
            }));
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _keepAlive.DisposeAsync();
    }
}
