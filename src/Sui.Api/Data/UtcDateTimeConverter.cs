using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Sui.Api.Data;

/// <summary>
/// Todas las fechas se guardan y se leen en UTC.
/// SQLite no guarda el "Kind" de un DateTime; este conversor lo marca como UTC al leer.
/// PostgreSQL (timestamptz) también exige fechas UTC, así que el mismo código sirve para ambos.
/// </summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime(),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
