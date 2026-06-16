using FlowPilot.Core.Domain.Enums;

namespace FlowPilot.Core.Domain.Entities;

/// <summary>
/// Representerar en uppladdad samtalsinspelning. GDPR-grinden sitter här:
/// transkribering får inte starta om GdprConsentConfirmed är false.
/// </summary>
public class Recording
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string FileName { get; init; }
    public required string UploaderSellerId { get; init; }

    /// <summary>E-postadressen används för att matcha inspelningen mot en Pipedrive-deal.</summary>
    public required string UploaderEmail { get; init; }

    public DateTimeOffset UploadedAt { get; init; } = DateTimeOffset.UtcNow;
    public RecordingStatus Status { get; set; } = RecordingStatus.Uploaded;

    /// <summary>Måste vara true innan n8n-workflowen triggas (GDPR-grind).</summary>
    public bool GdprConsentConfirmed { get; set; }

    public string? FailureReason { get; set; }
}
