using FlowPilot.Core.Domain.Entities;
using FlowPilot.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FlowPilot.Infrastructure.Persistence.Repositories;

public class TranscriptRepository(AppDbContext db) : ITranscriptRepository
{
    public async Task AddAsync(Transcript transcript, CancellationToken cancellationToken = default)
    {
        db.Transcripts.Add(transcript);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Transcript?> GetByRecordingIdAsync(Guid recordingId, CancellationToken cancellationToken = default) =>
        await db.Transcripts.FirstOrDefaultAsync(t => t.RecordingId == recordingId, cancellationToken);
}
