namespace FlowPilot.Core.Domain.Entities;

/// <summary>
/// Ett textsegment från diarization – vem sade vad och när.
/// Speaker-etiketten är "SPEAKER_00", "SPEAKER_01" o.s.v. från faster-whisper.
/// </summary>
public class TranscriptSegment
{
    public string Speaker { get; init; } = string.Empty;
    public string Text { get; init; } = string.Empty;
    public double StartSeconds { get; init; }
    public double EndSeconds { get; init; }
}
