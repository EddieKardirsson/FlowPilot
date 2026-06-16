using FlowPilot.Api.DTOs;

namespace FlowPilot.Api.Services;

public interface IDraftService
{
    Task<DraftDetailDto> IngestAsync(DraftIngestRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DraftSummaryDto>> GetPendingAsync(string sellerId, CancellationToken cancellationToken = default);
    Task<DraftDetailDto> GetByIdAsync(Guid id, string sellerId, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, UpdateDraftRequest request, string sellerId, CancellationToken cancellationToken = default);
    Task LinkDealAsync(Guid id, LinkDealRequest request, string sellerId, CancellationToken cancellationToken = default);
    Task ApproveAsync(Guid id, ApproveDraftRequest request, string sellerId, CancellationToken cancellationToken = default);
    Task RejectAsync(Guid id, string sellerId, CancellationToken cancellationToken = default);
    Task SendEmailAsync(Guid id, SendEmailRequest request, string sellerId, CancellationToken cancellationToken = default);
}
