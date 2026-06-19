using FlowPilot.Api.DTOs;
using FlowPilot.Core.Domain.Entities;
using FlowPilot.Core.Domain.Enums;
using FlowPilot.Core.Interfaces;
using FlowPilot.Core.Rules;

namespace FlowPilot.Api.Services;

public class DraftService(
    IDraftRepository draftRepository,
    IRecordingRepository recordingRepository,
    ITranscriptRepository transcriptRepository,
    ICrmClient crmClient,
    IEmailClient emailClient,
    IAuditLog auditLog,
    ILogger<DraftService> logger) : IDraftService
{
    // ── Ingest (kallas av n8n via POST /api/drafts/ingest) ──────────────────────

    public async Task<DraftDetailDto> IngestAsync(
        DraftIngestRequest request,
        CancellationToken cancellationToken = default)
    {
        var recording = await recordingRepository.GetByIdAsync(request.RecordingId, cancellationToken)
                        ?? throw new KeyNotFoundException(
                            $"Inspelning {request.RecordingId} hittades inte.");

        // Spara transkript
        var transcript = new Transcript
        {
            RecordingId = recording.Id,
            FullText = request.TranscriptText,
            ConfidenceScore = request.TranscriptConfidence,
            RetainUntil = DateTimeOffset.UtcNow.AddDays(30)
        };
        await transcriptRepository.AddAsync(transcript, cancellationToken);

        // Deal-matchning via uppladdarens e-post
        var (contactId, dealId, matchStatus, currentStageOrder) =
            await MatchDealAsync(recording.UploaderEmail, cancellationToken);

        // Bygg FieldSuggestions och kör affärsregler
        var fieldSuggestions = request.FieldSuggestions.Select(fs => new FieldSuggestion
        {
            FieldKey = fs.FieldKey,
            ProposedValue = fs.ProposedValue,
            ConfidenceScore = fs.ConfidenceScore
        }).ToList();

        var draft = new Draft
        {
            RecordingId = recording.Id,
            TranscriptId = transcript.Id,
            SellerId = recording.UploaderSellerId,
            PipedriveContactId = contactId,
            PipedriveDealId = dealId,
            MatchStatus = matchStatus,
            CrmNote = request.CrmNote,
            EmailDraft = request.EmailDraft,
            FieldSuggestions = fieldSuggestions
        };

        DraftValidator.ApplyRules(draft, currentStageOrder: currentStageOrder);

        await draftRepository.AddAsync(draft, cancellationToken);

        await auditLog.LogAsync(
            draft.Id, AuditAction.DraftCreated, actorId: "system",
            isAiGenerated: true,
            details: $"Ingest från n8n. Match: {matchStatus}. Fältförslag: {fieldSuggestions.Count}.",
            cancellationToken: cancellationToken);

        recording.Status = RecordingStatus.Processed;
        await recordingRepository.UpdateAsync(recording, cancellationToken);

        logger.LogInformation("Utkast {DraftId} skapat för säljare {SellerId}.", draft.Id, draft.SellerId);
        return await ToDetailDtoAsync(draft, cancellationToken);
    }

    // ── Hämta ──────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<DraftSummaryDto>> GetPendingAsync(
        string sellerId, CancellationToken cancellationToken = default)
    {
        var drafts = await draftRepository.GetPendingBySellerIdAsync(sellerId, cancellationToken);
        return drafts.Select(ToSummaryDto).ToList();
    }

    public async Task<DraftDetailDto> GetByIdAsync(
        Guid id, string sellerId, CancellationToken cancellationToken = default)
    {
        var draft = await GetOwnedDraftAsync(id, sellerId, cancellationToken);
        return await ToDetailDtoAsync(draft, cancellationToken);
    }

    // ── Redigera ───────────────────────────────────────────────────────────────

    public async Task UpdateAsync(
        Guid id, UpdateDraftRequest request, string sellerId,
        CancellationToken cancellationToken = default)
    {
        var draft = await GetOwnedDraftAsync(id, sellerId, cancellationToken);
        EnsurePendingApproval(draft);

        var changes = new List<string>();
        if (request.CrmNote is not null && request.CrmNote != draft.CrmNote)
        {
            draft.CrmNote = request.CrmNote;
            changes.Add("crm_note");
        }
        if (request.EmailDraft is not null && request.EmailDraft != draft.EmailDraft)
        {
            draft.EmailDraft = request.EmailDraft;
            changes.Add("email_draft");
        }

        if (changes.Count > 0)
        {
            await draftRepository.UpdateAsync(draft, cancellationToken);
            await auditLog.LogAsync(draft.Id, AuditAction.ManuallyEdited,
                actorId: sellerId, isAiGenerated: false,
                details: $"Mänsklig redigering av: {string.Join(", ", changes)}.",
                cancellationToken: cancellationToken);
        }
    }

    // ── Länka deal manuellt ────────────────────────────────────────────────────

    public async Task LinkDealAsync(
        Guid id, LinkDealRequest request, string sellerId,
        CancellationToken cancellationToken = default)
    {
        var draft = await GetOwnedDraftAsync(id, sellerId, cancellationToken);
        EnsurePendingApproval(draft);

        draft.PipedriveDealId = request.PipedriveDealId;
        draft.PipedriveContactId = request.PipedriveContactId;
        draft.MatchStatus = MatchStatus.Matched;

        await draftRepository.UpdateAsync(draft, cancellationToken);
        await auditLog.LogAsync(draft.Id, AuditAction.DealLinked,
            actorId: sellerId, isAiGenerated: false,
            details: $"Deal manuellt kopplad: {request.PipedriveDealId}.",
            cancellationToken: cancellationToken);
    }

    // ── Godkänn ────────────────────────────────────────────────────────────────

    public async Task ApproveAsync(
        Guid id, ApproveDraftRequest request, string sellerId,
        CancellationToken cancellationToken = default)
    {
        var draft = await GetOwnedDraftAsync(id, sellerId, cancellationToken);
        EnsurePendingApproval(draft);

        if (draft.MatchStatus != MatchStatus.Matched)
            throw new InvalidOperationException(
                "Utkastet kan inte godkännas förrän en deal kopplats manuellt (MatchStatus är inte Matched).");

        var confirmedIds = request.ExplicitlyConfirmedFieldIds?.ToHashSet() ?? new HashSet<Guid>();

        // Bestäm vilka fältförslag som ska skrivas till CRM
        var fieldsToWrite = new Dictionary<string, string>();
        foreach (var fs in draft.FieldSuggestions)
        {
            if (fs.Status == FieldSuggestionStatus.Proposed)
            {
                fs.Status = FieldSuggestionStatus.Accepted;
                fieldsToWrite[fs.FieldKey] = fs.ProposedValue;
            }
            else if (fs.Status == FieldSuggestionStatus.RequiresExplicitConfirmation
                     && confirmedIds.Contains(fs.Id))
            {
                fs.Status = FieldSuggestionStatus.Accepted;
                fieldsToWrite[fs.FieldKey] = fs.ProposedValue;
            }
            // NeedsVerification och icke-bekräftade RequiresExplicitConfirmation hoppas över
        }

        // Skriv till Pipedrive (ALDRIG utan föregående godkännande)
        logger.LogInformation(
            "Skriver CRM-anteckning och {Count} fält till deal {DealId}.",
            fieldsToWrite.Count, draft.PipedriveDealId);

        await crmClient.AddNoteAsync(draft.PipedriveDealId!, draft.CrmNote, cancellationToken);

        if (fieldsToWrite.Count > 0)
            await crmClient.UpdateDealFieldsAsync(draft.PipedriveDealId!, fieldsToWrite, cancellationToken);

        draft.Status = DraftStatus.Approved;
        draft.ReviewedAt = DateTimeOffset.UtcNow;
        draft.ReviewedBySellerId = sellerId;

        await draftRepository.UpdateAsync(draft, cancellationToken);

        await auditLog.LogAsync(draft.Id, AuditAction.DraftApproved,
            actorId: sellerId, isAiGenerated: false,
            details: $"Godkänt. Fält skrivna till CRM: {string.Join(", ", fieldsToWrite.Keys)}.",
            cancellationToken: cancellationToken);

        await auditLog.LogAsync(draft.Id, AuditAction.CrmUpdated,
            actorId: sellerId, isAiGenerated: false,
            details: $"Anteckning + {fieldsToWrite.Count} fält skrivna till Pipedrive deal {draft.PipedriveDealId}.",
            cancellationToken: cancellationToken);
    }

    // ── Avvisa ─────────────────────────────────────────────────────────────────

    public async Task RejectAsync(
        Guid id, string sellerId, CancellationToken cancellationToken = default)
    {
        var draft = await GetOwnedDraftAsync(id, sellerId, cancellationToken);
        EnsurePendingApproval(draft);

        draft.Status = DraftStatus.Rejected;
        draft.ReviewedAt = DateTimeOffset.UtcNow;
        draft.ReviewedBySellerId = sellerId;

        await draftRepository.UpdateAsync(draft, cancellationToken);
        await auditLog.LogAsync(draft.Id, AuditAction.DraftRejected,
            actorId: sellerId, isAiGenerated: false,
            cancellationToken: cancellationToken);

        logger.LogInformation("Utkast {DraftId} avvisat av {SellerId}.", id, sellerId);
    }

    // ── Skicka mejl ────────────────────────────────────────────────────────────

    public async Task SendEmailAsync(
        Guid id, SendEmailRequest request, string sellerId,
        CancellationToken cancellationToken = default)
    {
        var draft = await GetOwnedDraftAsync(id, sellerId, cancellationToken);

        if (string.IsNullOrWhiteSpace(draft.EmailDraft))
            throw new InvalidOperationException("Utkastet har inget mejlinnehåll att skicka.");

        // Mejl skickas ALDRIG automatiskt – detta anropas bara efter explicit "skicka"-action
        await emailClient.SendAsync(
            fromAddress: $"{sellerId}@flowpilot.io",
            toAddress: request.ToAddress,
            subject: request.Subject,
            body: draft.EmailDraft,
            cancellationToken: cancellationToken);

        await auditLog.LogAsync(draft.Id, AuditAction.EmailSent,
            actorId: sellerId, isAiGenerated: false,
            details: $"Mejl skickat till {request.ToAddress}.",
            cancellationToken: cancellationToken);
    }

    // ── Privata hjälpmetoder ───────────────────────────────────────────────────

    private async Task<Draft> GetOwnedDraftAsync(
        Guid id, string sellerId, CancellationToken cancellationToken)
    {
        var draft = await draftRepository.GetByIdAsync(id, cancellationToken)
                    ?? throw new KeyNotFoundException($"Utkast {id} hittades inte.");

        if (draft.SellerId != sellerId)
            throw new UnauthorizedAccessException("Du har inte behörighet till detta utkast.");

        return draft;
    }

    private static void EnsurePendingApproval(Draft draft)
    {
        if (draft.Status != DraftStatus.PendingApproval)
            throw new InvalidOperationException(
                $"Åtgärden kräver att utkastet har status PendingApproval (aktuell status: {draft.Status}).");
    }

    private async Task<(string? contactId, string? dealId, MatchStatus matchStatus, int? stageOrder)>
        MatchDealAsync(string uploaderEmail, CancellationToken cancellationToken)
    {
        var contacts = await crmClient.FindContactsByEmailAsync(uploaderEmail, cancellationToken);
        if (contacts.Count == 0)
            return (null, null, MatchStatus.Unmatched, null);

        var contact = contacts[0];
        var deals = await crmClient.GetOpenDealsForContactAsync(contact.Id, cancellationToken);

        return deals.Count switch
        {
            0 => (contact.Id, null, MatchStatus.Unmatched, null),
            1 => (contact.Id, deals[0].Id, MatchStatus.Matched, deals[0].StageOrder),
            _ => (contact.Id, null, MatchStatus.MultipleDeals, null)
        };
    }

    // ── Mappning ───────────────────────────────────────────────────────────────

    private static DraftSummaryDto ToSummaryDto(Draft d) => new(
        d.Id, d.RecordingId, d.Status, d.MatchStatus, d.PipedriveDealId,
        d.FieldSuggestions.Count(fs => fs.Status == FieldSuggestionStatus.Proposed),
        d.CreatedAt);

    private async Task<DraftDetailDto> ToDetailDtoAsync(Draft d, CancellationToken cancellationToken)
    {
        CrmContactDto? matchContact = null;
        IReadOnlyList<CrmDealCandidateDto> candidateDeals = [];

        if (d.MatchStatus is MatchStatus.MultipleDeals or MatchStatus.Unmatched)
        {
            var recording = await recordingRepository.GetByIdAsync(d.RecordingId, cancellationToken);
            if (recording is not null)
            {
                var contacts = await crmClient.FindContactsByEmailAsync(
                    recording.UploaderEmail, cancellationToken);

                if (contacts.Count > 0)
                {
                    matchContact = ToContactDto(contacts[0]);
                    var contactId = d.PipedriveContactId ?? contacts[0].Id;
                    var deals = await crmClient.GetOpenDealsForContactAsync(contactId, cancellationToken);
                    candidateDeals = deals.Select(ToDealDto).ToList();
                }
            }
        }

        return new DraftDetailDto(
            d.Id, d.RecordingId, d.Status, d.MatchStatus,
            d.PipedriveContactId, d.PipedriveDealId,
            d.CrmNote, d.EmailDraft,
            d.FieldSuggestions.Select(fs => new FieldSuggestionDto(
                fs.Id, fs.FieldKey, fs.ProposedValue, fs.CurrentValue,
                fs.ConfidenceScore, fs.Status)).ToList(),
            matchContact, candidateDeals,
            d.CreatedAt);
    }

    private static CrmContactDto ToContactDto(CrmContact c) =>
        new(c.Id, c.Name, c.Email);

    private static CrmDealCandidateDto ToDealDto(CrmDeal d) =>
        new(d.Id, d.Title, d.StageId, d.Value);
}
