using FlowPilot.Api.DTOs;

namespace FlowPilot.Api.Services;

public interface IRecordingService
{
    Task<RecordingUploadResponse> UploadAsync(
        IFormFile file,
        string sellerId,
        string sellerEmail,
        bool gdprConsentConfirmed,
        CancellationToken cancellationToken = default);
}
