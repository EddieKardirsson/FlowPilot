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
        CancellationToken cancellationToken = default)
    {
        // SQLite stöder inte DateTimeOffset i ORDER BY – sortera i minnet istället.
        // Fungerar med både SQLite (demo) och PostgreSQL (produktion).
        var drafts = await db.Drafts
            .Include(d => d.FieldSuggestions)
            .Where(d => d.SellerId == sellerId && d.Status == DraftStatus.PendingApproval)
            .ToListAsync(cancellationToken);
        return drafts.OrderByDescending(d => d.CreatedAt).ToList();
    }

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
