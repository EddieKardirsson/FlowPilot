namespace FlowPilot.Core.Interfaces;

/// <summary>
/// Abstraherar anrop till språkmodellen (Azure OpenAI EU / Mistral EU).
/// Leverantörsbyte sker enbart i Infrastructure – affärslogiken berörs inte.
/// </summary>
public interface ILlmClient
{
    /// <summary>
    /// Skickar ett transkript till modellen och får tillbaka strukturerad JSON
    /// enligt <see cref="LlmExtractionResult"/>.
    /// </summary>
    Task<LlmExtractionResult> ExtractDraftDataAsync(
        string transcriptText,
        string dealContext,
        CancellationToken cancellationToken = default);
}

public record LlmExtractionResult(
    string CrmNote,
    string EmailDraft,
    IReadOnlyList<LlmFieldSuggestion> FieldSuggestions);

public record LlmFieldSuggestion(
    string FieldKey,
    string ProposedValue,
    double ConfidenceScore);
