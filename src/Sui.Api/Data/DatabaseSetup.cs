using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Sui.Api.Data;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>"Sqlite" ahora. "Postgres" se agregará en la Fase 8 (despliegue en Azure).</summary>
    public string Provider { get; set; } = "Sqlite";

    /// <summary>Aplica las migraciones al arrancar. Solo en desarrollo y pruebas.</summary>
    public bool ApplyMigrationsOnStartup { get; set; }
}

public static class DatabaseSetup
{
    public const string ConnectionStringName = "Sui";

    public static IServiceCollection AddSuiDatabase(this IServiceCollection services)
    {
        services.AddOptions<DatabaseOptions>().BindConfiguration(DatabaseOptions.SectionName);

        services.AddDbContext<SuiDbContext>((serviceProvider, options) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var environment = serviceProvider.GetRequiredService<IHostEnvironment>();
            var database = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

            var connectionString = configuration.GetConnectionString(ConnectionStringName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"Falta la cadena de conexión 'ConnectionStrings:{ConnectionStringName}'.");
            }

            switch (database.Provider)
            {
                case "Sqlite":
                    options.UseSqlite(ResolveSqlitePath(connectionString, environment.ContentRootPath));
                    break;
                default:
                    throw new InvalidOperationException(
                        $"Proveedor de base de datos no soportado: '{database.Provider}'.");
            }
        });

        return services;
    }

    public static async Task ApplyMigrationsIfEnabledAsync(this WebApplication app)
    {
        var options = app.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        if (!options.ApplyMigrationsOnStartup)
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SuiDbContext>();
        await db.Database.MigrateAsync();
    }

    /// <summary>
    /// Una ruta relativa ("sui-dev.db") se resuelve contra la carpeta del proyecto, no contra
    /// la carpeta desde la que se lanzó el proceso. Así la base de datos siempre está en el mismo sitio.
    /// </summary>
    private static string ResolveSqlitePath(string connectionString, string contentRoot)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);
        var dataSource = builder.DataSource;

        var isSpecial = dataSource == ":memory:"
            || builder.Mode == SqliteOpenMode.Memory
            || dataSource.StartsWith("file:", StringComparison.OrdinalIgnoreCase);
        if (!isSpecial && !Path.IsPathRooted(dataSource))
        {
            builder.DataSource = Path.Combine(contentRoot, dataSource);
        }

        return builder.ToString();
    }
}
