using FlowPilot.Core.Domain.Enums;

namespace FlowPilot.Core.Domain.Entities;

/// <summary>
/// Ett förslag på att uppdatera ett specifikt Pipedrive-fält.
/// Status sätts av affärsreglerna i FieldWhitelist/DraftValidator innan persistens.
/// </summary>
public class FieldSuggestion
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid DraftId { get; set; }

    /// <summary>Pipedrive-fältets nyckel, t.ex. "stage_id" eller "next_activity_note".</summary>
    public required string FieldKey { get; init; }

    public required string ProposedValue { get; init; }
    public string? CurrentValue { get; init; }

    /// <summary>AI:ns konfidens för detta specifika värde (0.0–1.0).</summary>
    public double ConfidenceScore { get; init; }

    public FieldSuggestionStatus Status { get; set; } = FieldSuggestionStatus.Proposed;
}
