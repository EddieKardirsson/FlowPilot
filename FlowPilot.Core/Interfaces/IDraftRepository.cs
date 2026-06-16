using FlowPilot.Core.Domain.Entities;

namespace FlowPilot.Core.Interfaces;

public interface IDraftRepository
{
    Task<Draft?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Draft>> GetPendingBySellerIdAsync(string sellerId, CancellationToken cancellationToken = default);
    Task AddAsync(Draft draft, CancellationToken cancellationToken = default);
    Task UpdateAsync(Draft draft, CancellationToken cancellationToken = default);
}
