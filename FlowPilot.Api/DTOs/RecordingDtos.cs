namespace FlowPilot.Api.DTOs;

public record RecordingUploadResponse(
    Guid RecordingId,
    string Status,
    string Message);
