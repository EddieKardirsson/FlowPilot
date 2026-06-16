using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FlowPilot.Core.Interfaces;
using FlowPilot.Infrastructure.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FlowPilot.Infrastructure.Clients;

/// <summary>
/// Anropar Azure OpenAI (EU-region) via REST för strukturerad extraktion.
/// Leverantörsbyte till Mistral sker enbart här – affärslogiken berörs inte.
///
/// Konfidenspoäng är LLM:ens självskattning (0–1) – ett känt begränsat mått
/// som komplement till Whispers logprob-baserade konfidens.
/// </summary>
public class AzureOpenAiLlmClient(
    HttpClient httpClient,
    IOptions<AzureOpenAiSettings> settings,
    ILogger<AzureOpenAiLlmClient> logger) : ILlmClient
{
    private readonly AzureOpenAiSettings _settings = settings.Value;

    private const string SystemPrompt = """
        Du är ett verktyg som extraherar strukturerad säljinformation från transkriberade samtal.
        Returnera ENBART giltig JSON i det angivna formatet.
        VIKTIGT:
        - Hitta ALDRIG på information. Extrahera bara vad som faktiskt sades.
        - Om ett värde är oklart, sätt confidence under 0.6 och lämna proposed_value tomt.
        - Skriv crm_note och email_draft på svenska om inte kunden talade ett annat språk.
        - email_draft ska aldrig innehålla löften om pris eller leveransdatum som inte nämndes.
        """;

    public async Task<LlmExtractionResult> ExtractDraftDataAsync(
        string transcriptText,
        string dealContext,
        CancellationToken cancellationToken = default)
    {
        var userMessage = $$"""
            Dealkontext: {{dealContext}}

            Transkript:
            {{transcriptText}}

            Returnera JSON med exakt detta format:
            {
              "crm_note": "kort sammanfattning för CRM",
              "email_draft": "uppföljningsmejl till kunden",
              "field_suggestions": [
                {
                  "field_key": "stage_id|next_activity_note|next_activity_date|deal_value|label|expected_close_date|probability",
                  "proposed_value": "värde",
                  "confidence": 0.0-1.0
                }
              ]
            }
            """;

        var requestBody = new
        {
            messages = new[]
            {
                new { role = "system", content = SystemPrompt },
                new { role = "user", content = userMessage }
            },
            temperature = 0.2,
            response_format = new { type = "json_object" }
        };

        var url = $"{_settings.Endpoint}openai/deployments/{_settings.DeploymentName}" +
                  $"/chat/completions?api-version={_settings.ApiVersion}";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("api-key", _settings.ApiKey);
        request.Content = new StringContent(
            JsonSerializer.Serialize(requestBody),
            Encoding.UTF8,
            new MediaTypeHeaderValue("application/json"));

        logger.LogInformation("Skickar transkript till Azure OpenAI för strukturerad extraktion.");
        var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var completion = JsonSerializer.Deserialize<AzureCompletionResponse>(responseJson, JsonOptions)
                         ?? throw new InvalidOperationException("Tomt svar från Azure OpenAI.");

        var content = completion.Choices?.FirstOrDefault()?.Message?.Content
                      ?? throw new InvalidOperationException("Inget innehåll i svar från Azure OpenAI.");

        var extracted = JsonSerializer.Deserialize<ExtractedDraftData>(content, JsonOptions)
                        ?? throw new InvalidOperationException("Kunde inte deserialisera LLM-svar.");

        var suggestions = extracted.FieldSuggestions?.Select(s =>
            new LlmFieldSuggestion(s.FieldKey ?? string.Empty, s.ProposedValue ?? string.Empty, s.Confidence)
        ).ToList() ?? [];

        return new LlmExtractionResult(
            extracted.CrmNote ?? string.Empty,
            extracted.EmailDraft ?? string.Empty,
            suggestions);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private record AzureCompletionResponse(
        [property: JsonPropertyName("choices")] List<AzureChoice>? Choices);

    private record AzureChoice(
        [property: JsonPropertyName("message")] AzureMessage? Message);

    private record AzureMessage(
        [property: JsonPropertyName("content")] string? Content);

    private record ExtractedDraftData(
        [property: JsonPropertyName("crm_note")] string? CrmNote,
        [property: JsonPropertyName("email_draft")] string? EmailDraft,
        [property: JsonPropertyName("field_suggestions")] List<ExtractedFieldSuggestion>? FieldSuggestions);

    private record ExtractedFieldSuggestion(
        [property: JsonPropertyName("field_key")] string? FieldKey,
        [property: JsonPropertyName("proposed_value")] string? ProposedValue,
        [property: JsonPropertyName("confidence")] double Confidence);
}
