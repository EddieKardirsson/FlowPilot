using FlowPilot.Core.Domain.Entities;

namespace FlowPilot.Core.Interfaces;

public interface ITranscriptRepository
{
    Task AddAsync(Transcript transcript, CancellationToken cancellationToken = default);
    Task<Transcript?> GetByRecordingIdAsync(Guid recordingId, CancellationToken cancellationToken = default);
}
