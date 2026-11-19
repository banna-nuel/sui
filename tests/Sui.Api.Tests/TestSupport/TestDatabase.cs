using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Sui.Api.Data;

namespace Sui.Api.Tests.TestSupport;

/// <summary>
/// Base de datos SQLite en memoria con las migraciones reales aplicadas.
/// Existe mientras la conexión esté abierta.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    private TestDatabase()
    {
    }

    public static async Task<TestDatabase> CreateAsync()
    {
        var database = new TestDatabase();
        await database._connection.OpenAsync();

        await using var context = database.CreateContext();
        await context.Database.MigrateAsync();

        return database;
    }

    /// <summary>Un contexto nuevo por operación, igual que en una petición HTTP real.</summary>
    public SuiDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<SuiDbContext>().UseSqlite(_connection).Options);

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
