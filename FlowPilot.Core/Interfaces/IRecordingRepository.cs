using FlowPilot.Core.Domain.Entities;

namespace FlowPilot.Core.Interfaces;

public interface IRecordingRepository
{
    Task<Recording?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Recording recording, CancellationToken cancellationToken = default);
    Task UpdateAsync(Recording recording, CancellationToken cancellationToken = default);
}
