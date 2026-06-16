using FlowPilot.Core.Domain.Entities;
using FlowPilot.Core.Domain.Enums;

namespace FlowPilot.Core.Interfaces;

public interface IAuditLog
{
    Task LogAsync(
        Guid draftId,
        AuditAction action,
        string actorId,
        bool isAiGenerated,
        string? details = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLogEntry>> GetByDraftIdAsync(
        Guid draftId,
        CancellationToken cancellationToken = default);
}
