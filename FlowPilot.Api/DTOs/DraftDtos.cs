using FlowPilot.Core.Domain.Enums;

namespace FlowPilot.Api.DTOs;

// --- Ingest (från n8n) ---

public record DraftIngestRequest(
    Guid RecordingId,
    string TranscriptText,
    double TranscriptConfidence,
    string CrmNote,
    string EmailDraft,
    IReadOnlyList<IngestFieldSuggestion> FieldSuggestions);

public record IngestFieldSuggestion(
    string FieldKey,
    string ProposedValue,
    double ConfidenceScore);

// --- List & detalj (till säljaren) ---

public record DraftSummaryDto(
    Guid Id,
    Guid RecordingId,
    DraftStatus Status,
    MatchStatus MatchStatus,
    string? PipedriveDealId,
    int PendingFieldSuggestions,
    DateTimeOffset CreatedAt);

public record CrmContactDto(string Id, string Name, string Email);

public record CrmDealCandidateDto(
    string Id,
    string Title,
    string StageId,
    decimal Value);

public record DraftDetailDto(
    Guid Id,
    Guid RecordingId,
    DraftStatus Status,
    MatchStatus MatchStatus,
    string? PipedriveContactId,
    string? PipedriveDealId,
    string CrmNote,
    string? EmailDraft,
    IReadOnlyList<FieldSuggestionDto> FieldSuggestions,
    CrmContactDto? MatchContact,
    IReadOnlyList<CrmDealCandidateDto> CandidateDeals,
    DateTimeOffset CreatedAt);

public record FieldSuggestionDto(
    Guid Id,
    string FieldKey,
    string ProposedValue,
    string? CurrentValue,
    double ConfidenceScore,
    FieldSuggestionStatus Status);

// --- Uppdatera (säljaren redigerar) ---

public record UpdateDraftRequest(
    string? CrmNote,
    string? EmailDraft);

// --- Godkänn ---

/// <summary>
/// Fält-ID:n som säljaren explicit bekräftar (t.ex. won/lost, stor värdeändring).
/// Förslag med RequiresExplicitConfirmation tillämpas BARA om de finns här.
/// </summary>
public record ApproveDraftRequest(
    IReadOnlyList<Guid>? ExplicitlyConfirmedFieldIds);

// --- Skicka mejl ---

public record SendEmailRequest(
    string ToAddress,
    string Subject);

// --- Länka deal manuellt ---

public record LinkDealRequest(string PipedriveDealId, string PipedriveContactId);
