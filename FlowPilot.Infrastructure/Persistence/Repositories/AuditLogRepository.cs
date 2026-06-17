using FlowPilot.Core.Domain.Entities;
using FlowPilot.Core.Domain.Enums;
using FlowPilot.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FlowPilot.Infrastructure.Persistence.Repositories;

public class AuditLogRepository(AppDbContext db) : IAuditLog
{
    public async Task LogAsync(
        Guid draftId,
        AuditAction action,
        string actorId,
        bool isAiGenerated,
        string? details = null,
        CancellationToken cancellationToken = default)
    {
        db.AuditLogEntries.Add(new AuditLogEntry
        {
            DraftId = draftId,
            Action = action,
            ActorId = actorId,
            IsAiGenerated = isAiGenerated,
            Details = details
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AuditLogEntry>> GetByDraftIdAsync(
        Guid draftId,
        CancellationToken cancellationToken = default)
    {
        // SQLite stöder inte DateTimeOffset i ORDER BY – sortera i minnet.
        var entries = await db.AuditLogEntries
            .Where(a => a.DraftId == draftId)
            .ToListAsync(cancellationToken);
        return entries.OrderBy(a => a.OccurredAt).ToList();
    }
}
