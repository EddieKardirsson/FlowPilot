using FlowPilot.Api.DTOs;
using FlowPilot.Api.Services;
using FlowPilot.Infrastructure.Settings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace FlowPilot.Api.Controllers;

[ApiController]
[Route("api/drafts")]
public class DraftsController(
    IDraftService draftService,
    IOptions<N8nSettings> n8nOptions) : ControllerBase
{
    private readonly N8nSettings _n8n = n8nOptions.Value;

    // ── n8n → API: ta emot strukturerat utkast ────────────────────────────────

    /// <summary>
    /// Anropas av n8n-workflowen efter transkribering och LLM-extraktion.
    /// Autentiseras via X-N8n-Secret-header (delad hemlighet).
    /// </summary>
    [HttpPost("ingest")]
    [ProducesResponseType(typeof(DraftDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Ingest(
        [FromBody] DraftIngestRequest request,
        [FromHeader(Name = "X-N8n-Secret")] string? inboundSecret,
        CancellationToken cancellationToken)
    {
        if (inboundSecret != _n8n.InboundSecret)
            return Unauthorized(new { error = "Ogiltig eller saknad X-N8n-Secret." });

        var draft = await draftService.IngestAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = draft.Id }, draft);
    }

    // ── Säljaren hämtar sina utkast ───────────────────────────────────────────

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DraftSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPending(CancellationToken cancellationToken)
    {
        var sellerId = GetSellerId();
        if (sellerId is null) return BadRequest(new { error = "X-Seller-Id header saknas." });

        var drafts = await draftService.GetPendingAsync(sellerId, cancellationToken);
        return Ok(drafts);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DraftDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var sellerId = GetSellerId();
        if (sellerId is null) return BadRequest(new { error = "X-Seller-Id header saknas." });

        var draft = await draftService.GetByIdAsync(id, sellerId, cancellationToken);
        return Ok(draft);
    }

    // ── Säljaren redigerar ────────────────────────────────────────────────────

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(
        Guid id, [FromBody] UpdateDraftRequest request, CancellationToken cancellationToken)
    {
        var sellerId = GetSellerId();
        if (sellerId is null) return BadRequest(new { error = "X-Seller-Id header saknas." });

        await draftService.UpdateAsync(id, request, sellerId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/link-deal")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LinkDeal(
        Guid id, [FromBody] LinkDealRequest request, CancellationToken cancellationToken)
    {
        var sellerId = GetSellerId();
        if (sellerId is null) return BadRequest(new { error = "X-Seller-Id header saknas." });

        await draftService.LinkDealAsync(id, request, sellerId, cancellationToken);
        return NoContent();
    }

    // ── Godkänn / avvisa ──────────────────────────────────────────────────────

    /// <summary>
    /// Godkänner utkastet och skriver till Pipedrive.
    /// ExplicitlyConfirmedFieldIds krävs för fält med RequiresExplicitConfirmation
    /// (t.ex. won/lost-ändring, stor värdeändring).
    /// </summary>
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Approve(
        Guid id, [FromBody] ApproveDraftRequest request, CancellationToken cancellationToken)
    {
        var sellerId = GetSellerId();
        if (sellerId is null) return BadRequest(new { error = "X-Seller-Id header saknas." });

        await draftService.ApproveAsync(id, request, sellerId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reject(Guid id, CancellationToken cancellationToken)
    {
        var sellerId = GetSellerId();
        if (sellerId is null) return BadRequest(new { error = "X-Seller-Id header saknas." });

        await draftService.RejectAsync(id, sellerId, cancellationToken);
        return NoContent();
    }

    // ── Skicka mejl (explicit säljaraction) ───────────────────────────────────

    [HttpPost("{id:guid}/send-email")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SendEmail(
        Guid id, [FromBody] SendEmailRequest request, CancellationToken cancellationToken)
    {
        var sellerId = GetSellerId();
        if (sellerId is null) return BadRequest(new { error = "X-Seller-Id header saknas." });

        await draftService.SendEmailAsync(id, request, sellerId, cancellationToken);
        return NoContent();
    }

    // ── Hjälp ─────────────────────────────────────────────────────────────────

    private string? GetSellerId() =>
        Request.Headers["X-Seller-Id"].FirstOrDefault();
}
