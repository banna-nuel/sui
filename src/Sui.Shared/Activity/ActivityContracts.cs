namespace Sui.Shared.Activity;

/// <summary>
/// Un evento de la cuenta apto para mostrar: tipo, texto breve en español y fecha.
/// Nunca incluye IP, tokens ni secretos.
/// </summary>
public sealed record ActivityItemDto(Guid Id, string Type, string Text, DateTime OccurredAt);

/// <summary>
/// Página de actividad, del más nuevo al más viejo. Para pedir la siguiente página se pasa
/// <see cref="NextBefore"/> como parámetro "before". Null cuando no hay más.
/// </summary>
public sealed record ActivityPageResponse(IReadOnlyList<ActivityItemDto> Items, DateTime? NextBefore);
