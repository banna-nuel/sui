using Sui.Shared.Chat;

namespace Sui.Api.Data.Entities;

/// <summary>Mensaje del chat entre el celular y la IA del agente. Se usa a partir de la Fase 5.</summary>
public sealed class ChatMessage
{
    public Guid Id { get; set; }

    public Guid LinkId { get; set; }

    public Link Link { get; set; } = null!;

    public ChatRole Role { get; set; }

    public required string Content { get; set; }

    public DateTime CreatedAt { get; set; }
}
