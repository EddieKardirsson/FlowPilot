using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FlowPilot.Core.Interfaces;
using FlowPilot.Infrastructure.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FlowPilot.Infrastructure.Clients;

public class PipedriveClient(
    HttpClient httpClient,
    IOptions<PipedriveSettings> settings,
    ILogger<PipedriveClient> logger) : ICrmClient
{
    private readonly PipedriveSettings _settings = settings.Value;

    public async Task<IReadOnlyList<CrmContact>> FindContactsByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var url = $"{_settings.BaseUrl}/persons/search?term={Uri.EscapeDataString(email)}" +
                  $"&fields=email&api_token={_settings.ApiToken}";

        var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var result = JsonSerializer.Deserialize<PipedriveListResponse<PipedrivePersonItem>>(json, JsonOptions);

        return result?.Data?.Items?
            .Select(i => new CrmContact(
                i.Item?.Id.ToString() ?? string.Empty,
                i.Item?.Name ?? string.Empty,
                email))
            .ToList() ?? [];
    }

    public async Task<IReadOnlyList<CrmDeal>> GetOpenDealsForContactAsync(
        string contactId,
        CancellationToken cancellationToken = default)
    {
        var url = $"{_settings.BaseUrl}/persons/{contactId}/deals" +
                  $"?status=open&api_token={_settings.ApiToken}";

        var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var result = JsonSerializer.Deserialize<PipedriveDataResponse<List<PipedriveDealItem>>>(json, JsonOptions);

        return result?.Data?
            .Select(d => new CrmDeal(
                d.Id.ToString(),
                d.Title ?? string.Empty,
                d.StageId.ToString(),
                d.StageOrderNr,
                d.UserId?.Value.ToString() ?? string.Empty,
                (decimal)(d.Value ?? 0)))
            .ToList() ?? [];
    }

    public async Task AddNoteAsync(
        string dealId,
        string noteText,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Skriver CRM-anteckning på deal {DealId}.", dealId);

        var body = JsonSerializer.Serialize(new
        {
            content = noteText,
            deal_id = int.Parse(dealId),
            pinned_to_deal_flag = false
        });

        var url = $"{_settings.BaseUrl}/notes?api_token={_settings.ApiToken}";
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(body, Encoding.UTF8, new MediaTypeHeaderValue("application/json"))
        };

        var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task UpdateDealFieldsAsync(
        string dealId,
        IReadOnlyDictionary<string, string> fields,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Uppdaterar fält på deal {DealId}: {Fields}.", dealId, string.Join(", ", fields.Keys));

        var body = JsonSerializer.Serialize(fields);
        var url = $"{_settings.BaseUrl}/deals/{dealId}?api_token={_settings.ApiToken}";

        using var request = new HttpRequestMessage(HttpMethod.Put, url)
        {
            Content = new StringContent(body, Encoding.UTF8, new MediaTypeHeaderValue("application/json"))
        };

        var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // --- Pipedrive-svarsmodeller ---
    private record PipedriveListResponse<T>(
        [property: JsonPropertyName("data")] PipedriveSearchData<T>? Data);

    private record PipedriveSearchData<T>(
        [property: JsonPropertyName("items")] List<T>? Items);

    private record PipedrivePersonItem(
        [property: JsonPropertyName("item")] PipedrivePerson? Item);

    private record PipedrivePerson(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("name")] string? Name);

    private record PipedriveDataResponse<T>(
        [property: JsonPropertyName("data")] T? Data);

    private record PipedriveDealItem(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("title")] string? Title,
        [property: JsonPropertyName("stage_id")] int StageId,
        [property: JsonPropertyName("stage_order_nr")] int StageOrderNr,
        [property: JsonPropertyName("user_id")] PipedriveUser? UserId,
        [property: JsonPropertyName("value")] double? Value);

    private record PipedriveUser(
        [property: JsonPropertyName("value")] int Value);
}
