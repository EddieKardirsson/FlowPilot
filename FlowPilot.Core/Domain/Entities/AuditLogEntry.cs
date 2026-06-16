using FlowPilot.Core.Domain.Enums;

namespace FlowPilot.Core.Domain.Entities;

/// <summary>
/// Oföränderlig loggpost som skiljer AI-genererat innehåll från mänskliga ändringar.
/// Används för spårbarhet och för att möjliggöra rensning av AI-skrivna fält.
/// </summary>
public class AuditLogEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid DraftId { get; init; }
    public AuditAction Action { get; init; }

    /// <summary>SäljarId eller "system" när AI:n är aktören.</summary>
    public required string ActorId { get; init; }

    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Strukturerad beskrivning av vad som ändrades (fält, gammalt/nytt värde).</summary>
    public string? Details { get; init; }

    /// <summary>True när posten härstammar från AI-output (inte en mänsklig redigering).</summary>
    public bool IsAiGenerated { get; init; }
}
