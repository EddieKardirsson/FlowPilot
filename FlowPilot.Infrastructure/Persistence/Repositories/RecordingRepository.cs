using FlowPilot.Core.Domain.Entities;
using FlowPilot.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FlowPilot.Infrastructure.Persistence.Repositories;

public class RecordingRepository(AppDbContext db) : IRecordingRepository
{
    public async Task<Recording?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.Recordings.FindAsync([id], cancellationToken);

    public async Task AddAsync(Recording recording, CancellationToken cancellationToken = default)
    {
        db.Recordings.Add(recording);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Recording recording, CancellationToken cancellationToken = default)
    {
        db.Recordings.Update(recording);
        await db.SaveChangesAsync(cancellationToken);
    }
}
