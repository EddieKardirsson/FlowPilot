using FlowPilot.Api.DTOs;
using FlowPilot.Api.Services;
using FlowPilot.Core.Domain.Entities;
using FlowPilot.Core.Domain.Enums;
using FlowPilot.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace FlowPilot.Api.Controllers;

/// <summary>
/// Demo-endpoints – aktiva enbart när DemoMode=true.
/// Används för att seeda databasen inför demo/presentation.
/// </summary>
[ApiController]
[Route("api/demo")]
public class DemoController(
    IConfiguration configuration,
    IDraftService draftService,
    IRecordingRepository recordingRepository) : ControllerBase
{
    /// <summary>
    /// Skapar tre demo-utkast som täcker de viktigaste UI-scenarierna.
    /// Idempotent – returnerar 200 OK även om seed redan körts.
    /// </summary>
    [HttpPost("seed")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Seed(CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>("DemoMode"))
            return StatusCode(403, new { error = "Demo-endpoints är enbart aktiva när DemoMode=true." });

        var results = new List<object>();

        // ── Scenario 1: Matchad deal, normala fältförslag ──────────────────
        // Visa: happy path – AI-badge, konfidensfärger, godkänn → skriver till CRM
        var r1 = await CreateRecording("anna@demo.flowpilot", "anna", cancellationToken);
        var d1 = await draftService.IngestAsync(new DraftIngestRequest(
            RecordingId: r1.Id,
            TranscriptText:
                "SPEAKER_00 (Anna): Hej Erik, jag ringer angående er intresseanmälan för " +
                "Enterprise-paketet.\n" +
                "SPEAKER_01 (Erik): Hej Anna! Ja precis, vi är definitivt intresserade. " +
                "Vi har ett budget på ungefär 250 000 kronor och siktar på att kunna starta " +
                "i september.\n" +
                "SPEAKER_00 (Anna): Perfekt, jag skickar en offert denna vecka. Vi bokar " +
                "ett uppföljningsmöte om två veckor?\n" +
                "SPEAKER_01 (Erik): Absolut, det låter bra.",
            TranscriptConfidence: 0.93,
            CrmNote:
                "Samtal med Erik Lindgren, SveaTech. Intresse för Enterprise-paketet bekräftat. " +
                "Budget ~250 000 kr. Önskar start i september. Anna skickar offert denna vecka. " +
                "Uppföljningsmöte inbokat om 2 veckor.",
            EmailDraft:
                "Hej Erik,\n\nTack för bra samtal idag! Som vi pratade om skickar jag " +
                "offerten för Enterprise-paketet under veckan.\n\n" +
                "Jag föreslår att vi bokar ett uppföljningsmöte om två veckor för att gå " +
                "igenom detaljerna. Passar det dig den 1 juli kl 10?\n\n" +
                "Med vänliga hälsningar,\nAnna",
            FieldSuggestions:
            [
                new IngestFieldSuggestion("deal_value",         "245000",     0.88),
                new IngestFieldSuggestion("close_time",         "2026-09-30", 0.78),
                new IngestFieldSuggestion("next_activity_date", "2026-07-01", 0.91),
                new IngestFieldSuggestion("stage_id",           "proposal",   0.82),
            ]
        ), cancellationToken);
        results.Add(new { scenario = "Matchad deal – normal godkännning", draftId = d1.Id });

        // ── Scenario 2: Flera deals – kräver manuell länkning ──────────────
        // Visa: MultipleDeals-varning, link-deal-formulär, sedan godkänn
        var r2 = await CreateRecording("björn@demo.flowpilot", "björn", cancellationToken);
        var d2 = await draftService.IngestAsync(new DraftIngestRequest(
            RecordingId: r2.Id,
            TranscriptText:
                "SPEAKER_00 (Björn): Hej Maria, snabb uppdatering om cloud-projektet.\n" +
                "SPEAKER_01 (Maria): Hej! Ja, vi hann inte klart förra veckan men vi är " +
                "på gång. Nya kontaktpersonen är Peter Holm, peter.holm@techbolag.se.\n" +
                "SPEAKER_00 (Björn): Bra, noterar det. Vi tar ett möte nästa torsdag?\n" +
                "SPEAKER_01 (Maria): Perfekt.",
            TranscriptConfidence: 0.87,
            CrmNote:
                "Statusuppdatering med Maria Johansson, TechBolag. Projektet försenat men " +
                "på rätt spår. Ny kontaktperson: Peter Holm (peter.holm@techbolag.se). " +
                "Möte nästa torsdag.",
            EmailDraft:
                "Hej Maria,\n\nTack för uppdateringen! Jag noterar att Peter Holm tar " +
                "över som kontaktperson framöver.\n\n" +
                "Vi ses nästa torsdag som planerat.\n\nMed vänliga hälsningar,\nBjörn",
            FieldSuggestions:
            [
                new IngestFieldSuggestion("contact_email", "peter.holm@techbolag.se", 0.95),
                new IngestFieldSuggestion("contact_name",  "Peter Holm",              0.94),
                new IngestFieldSuggestion("next_activity_date", "2026-06-25",         0.83),
            ]
        ), cancellationToken);
        results.Add(new { scenario = "Flera deals – kräver manuell länkning", draftId = d2.Id });

        // ── Scenario 3: Känslig ändring – kräver explicit bekräftelse ──────
        // Visa: RequiresExplicitConfirmation-rad (stage_id won), NeedsVerification-rad
        var r3 = await CreateRecording("carl@demo.flowpilot", "carl", cancellationToken);
        var d3 = await draftService.IngestAsync(new DraftIngestRequest(
            RecordingId: r3.Id,
            TranscriptText:
                "SPEAKER_00 (Carl): Hej Jonas, ni har bestämt er?\n" +
                "SPEAKER_01 (Jonas): Ja! Vi kör på piloten. Fakturera 15 000 kr.\n" +
                "SPEAKER_00 (Carl): Toppen, välkommen!\n" +
                "SPEAKER_01 (Jonas): Tack. Vi pratar priser för helimplementationen " +
                "sedan, förmodligen runt 200 000 kr kanske.",
            TranscriptConfidence: 0.89,
            CrmNote:
                "Jonas Eriksson bekräftade köp av pilot (15 000 kr). Välkomnad som kund. " +
                "Nämner eventuell helimplementation (~200 000 kr) men inget beslut fattat.",
            EmailDraft:
                "Hej Jonas,\n\nFantastiskt – välkommen som kund! Jag skickar fakturan " +
                "för piloten (15 000 kr) under dagen.\n\n" +
                "Vi stämmer av om helimplementationen när piloten är igång.\n\n" +
                "Med vänliga hälsningar,\nCarl",
            FieldSuggestions:
            [
                new IngestFieldSuggestion("deal_value", "15000",  0.97),
                new IngestFieldSuggestion("stage_id",   "won",    0.91),   // → RequiresExplicitConfirmation
                new IngestFieldSuggestion("deal_value", "200000", 0.42),   // → NeedsVerification (låg konfidens)
            ]
        ), cancellationToken);
        results.Add(new { scenario = "Won-ändring + osäkert värde – kräver explicit bekräftelse", draftId = d3.Id });

        return Ok(new
        {
            message = "Demo-databasen seedades. Logga in med säljar-ID nedan och utforska utkasten.",
            loginInstructions = new
            {
                sellerIds = new[] { "anna", "björn", "carl" },
                url       = "http://localhost:3000"
            },
            drafts = results
        });
    }

    private async Task<Recording> CreateRecording(
        string email, string sellerId, CancellationToken ct)
    {
        var rec = new Recording
        {
            FileName             = $"samtal-{sellerId}-{DateTime.UtcNow:yyyyMMdd}.mp3",
            UploaderSellerId     = sellerId,
            UploaderEmail        = email,
            GdprConsentConfirmed = true,
            Status               = RecordingStatus.Processed
        };
        await recordingRepository.AddAsync(rec, ct);
        return rec;
    }
}
