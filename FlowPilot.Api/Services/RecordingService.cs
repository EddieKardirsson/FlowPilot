using System.Net.Http.Json;
using FlowPilot.Api.DTOs;
using FlowPilot.Core.Domain.Entities;
using FlowPilot.Core.Domain.Enums;
using FlowPilot.Core.Interfaces;
using FlowPilot.Infrastructure.Settings;
using Microsoft.Extensions.Options;

namespace FlowPilot.Api.Services;

public class RecordingService(
    IRecordingRepository recordingRepository,
    IFileStore fileStore,
    IHttpClientFactory httpClientFactory,
    IOptions<N8nSettings> n8nOptions,
    ILogger<RecordingService> logger) : IRecordingService
{
    private readonly N8nSettings _n8n = n8nOptions.Value;

    public async Task<RecordingUploadResponse> UploadAsync(
        IFormFile file,
        string sellerId,
        string sellerEmail,
        bool gdprConsentConfirmed,
        CancellationToken cancellationToken = default)
    {
        if (!gdprConsentConfirmed)
            throw new InvalidOperationException(
                "GDPR-samtycke måste bekräftas innan inspelningen kan behandlas.");

        await using var stream = file.OpenReadStream();
        var fileKey = await fileStore.SaveAsync(file.FileName, stream, cancellationToken);

        var recording = new Recording
        {
            FileName = file.FileName,
            UploaderSellerId = sellerId,
            UploaderEmail = sellerEmail,
            GdprConsentConfirmed = true,
            Status = RecordingStatus.Uploaded
        };

        await recordingRepository.AddAsync(recording, cancellationToken);

        logger.LogInformation(
            "Inspelning {RecordingId} sparad. Triggar n8n-workflow.", recording.Id);

        await TriggerN8nAsync(recording.Id, fileKey, sellerEmail, cancellationToken);

        recording.Status = RecordingStatus.Processing;
        await recordingRepository.UpdateAsync(recording, cancellationToken);

        return new RecordingUploadResponse(
            recording.Id,
            recording.Status.ToString(),
            "Inspelningen är mottagen och transkriberas. Utkastet visas inom kort i din inkorg.");
    }

    private async Task TriggerN8nAsync(
        Guid recordingId, string fileKey, string uploaderEmail, CancellationToken cancellationToken)
    {
        try
        {
            var client = httpClientFactory.CreateClient("n8n");
            using var request = new HttpRequestMessage(HttpMethod.Post, _n8n.RecordingUploadedWebhookUrl);
            request.Headers.Add("X-Webhook-Secret", _n8n.OutboundSecret);
            request.Content = JsonContent.Create(new { recordingId, fileKey, uploaderEmail });

            var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                logger.LogWarning(
                    "n8n svarade med {Status} för recording {RecordingId}.",
                    response.StatusCode, recordingId);
        }
        catch (Exception ex)
        {
            // Logga men kasta inte vidare – inspelningen är sparad och kan köas om.
            logger.LogError(ex, "Kunde inte trigga n8n för recording {RecordingId}.", recordingId);
        }
    }
}
