using FlowPilot.Core.Domain.Enums;

namespace FlowPilot.Core.Domain.Entities;

/// <summary>
/// AI-genererat utkast som väntar på säljarens godkännande.
/// Inget lämnar systemet (CRM/mejl) förrän Status är Approved och
/// säljaren aktivt har triggat skrivningen.
/// </summary>
public class Draft
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid RecordingId { get; init; }
    public Guid TranscriptId { get; init; }

    /// <summary>Säljaren som ägde inspelningen – ser och godkänner bara sina egna utkast.</summary>
    public required string SellerId { get; init; }

    public string? PipedriveContactId { get; set; }
    public string? PipedriveDealId { get; set; }
    public MatchStatus MatchStatus { get; set; } = MatchStatus.Unmatched;
    public DraftStatus Status { get; set; } = DraftStatus.PendingApproval;

    /// <summary>AI-genererad CRM-anteckning – redigerbar av säljaren.</summary>
    public required string CrmNote { get; set; }

    /// <summary>AI-genererat uppföljningsmejl – redigerbart, skickas aldrig automatiskt.</summary>
    public string? EmailDraft { get; set; }

    public List<FieldSuggestion> FieldSuggestions { get; init; } = [];

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? ReviewedBySellerId { get; set; }
}
