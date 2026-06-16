using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using FlowPilot.Core.Domain.Entities;
using FlowPilot.Core.Interfaces;
using FlowPilot.Infrastructure.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FlowPilot.Infrastructure.Clients;

/// <summary>
/// Kallar faster-whisper-server (självhostad i EU) via HTTP multipart-upload.
/// Returnerar transkript med speaker diarization.
/// </summary>
public class FasterWhisperClient(
    HttpClient httpClient,
    IOptions<WhisperSettings> settings,
    ILogger<FasterWhisperClient> logger) : ITranscriptionClient
{
    private readonly WhisperSettings _settings = settings.Value;

    public async Task<Transcript> TranscribeAsync(
        Guid recordingId,
        Stream audioStream,
        CancellationToken cancellationToken = default)
    {
        using var form = new MultipartFormDataContent();
        var audioContent = new StreamContent(audioStream);
        audioContent.Headers.ContentType = new MediaTypeHeaderValue("audio/mpeg");
        form.Add(audioContent, "audio_file", "recording.mp3");
        form.Add(new StringContent("sv"), "language");
        form.Add(new StringContent("true"), "diarize");

        logger.LogInformation("Skickar inspelning {RecordingId} till Whisper för transkribering.", recordingId);

        var response = await httpClient.PostAsync("/asr", form, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var result = JsonSerializer.Deserialize<WhisperResponse>(json, JsonOptions)
                     ?? throw new InvalidOperationException("Tomt svar från Whisper.");

        var segments = result.Segments?.Select(s => new TranscriptSegment
        {
            Speaker = s.Speaker ?? "SPEAKER_00",
            Text = s.Text ?? string.Empty,
            StartSeconds = s.Start,
            EndSeconds = s.End
        }).ToList() ?? [];

        var avgConfidence = result.Segments?.Count > 0
            ? result.Segments.Average(s => Math.Exp(s.AvgLogprob))
            : 0.5;

        return new Transcript
        {
            RecordingId = recordingId,
            FullText = result.Text ?? string.Empty,
            Segments = segments,
            ConfidenceScore = Math.Clamp(avgConfidence, 0.0, 1.0),
            RetainUntil = DateTimeOffset.UtcNow.AddDays(_settings.RetentionDays)
        };
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private record WhisperResponse(
        [property: JsonPropertyName("text")] string? Text,
        [property: JsonPropertyName("segments")] List<WhisperSegment>? Segments);

    private record WhisperSegment(
        [property: JsonPropertyName("text")] string? Text,
        [property: JsonPropertyName("start")] double Start,
        [property: JsonPropertyName("end")] double End,
        [property: JsonPropertyName("speaker")] string? Speaker,
        [property: JsonPropertyName("avg_logprob")] double AvgLogprob);
}
