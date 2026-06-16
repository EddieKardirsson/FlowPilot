using FlowPilot.Core.Domain.Entities;
using FlowPilot.Core.Domain.Enums;
using FlowPilot.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FlowPilot.Infrastructure.Persistence.Repositories;

public class DraftRepository(AppDbContext db) : IDraftRepository
{
    public async Task<Draft?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.Drafts
            .Include(d => d.FieldSuggestions)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Draft>> GetPendingBySellerIdAsync(
        string sellerId,
        CancellationToken cancellationToken = default) =>
        await db.Drafts
            .Include(d => d.FieldSuggestions)
            .Where(d => d.SellerId == sellerId && d.Status == DraftStatus.PendingApproval)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Draft draft, CancellationToken cancellationToken = default)
    {
        db.Drafts.Add(draft);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Draft draft, CancellationToken cancellationToken = default)
    {
        db.Drafts.Update(draft);
        await db.SaveChangesAsync(cancellationToken);
    }
}
