using FlowPilot.Core.Domain.Entities;

namespace FlowPilot.Core.Interfaces;

/// <summary>
/// Abstraherar transkribering (faster-whisper via HTTP).
/// Implementeras i Infrastructure; ersättbart utan att röra affärslogiken.
/// </summary>
public interface ITranscriptionClient
{
    Task<Transcript> TranscribeAsync(
        Guid recordingId,
        Stream audioStream,
        CancellationToken cancellationToken = default);
}
