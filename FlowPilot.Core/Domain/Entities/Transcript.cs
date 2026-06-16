namespace FlowPilot.Core.Domain.Entities;

/// <summary>
/// Transkriptet som faster-whisper producerat för en Recording.
/// Sparas temporärt (dataminimering) – raderas efter konfigurerad lagringsperiod.
/// </summary>
public class Transcript
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid RecordingId { get; init; }
    public required string FullText { get; init; }
    public IReadOnlyList<TranscriptSegment> Segments { get; init; } = [];

    /// <summary>Aggregerat konfidenstal från Whisper (0.0–1.0).</summary>
    public double ConfidenceScore { get; init; }

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Datum efter vilket transkriptet ska raderas (dataminimering).</summary>
    public DateTimeOffset RetainUntil { get; init; }
}
