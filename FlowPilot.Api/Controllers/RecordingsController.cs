using FlowPilot.Api.DTOs;
using FlowPilot.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FlowPilot.Api.Controllers;

[ApiController]
[Route("api/recordings")]
public class RecordingsController(IRecordingService recordingService) : ControllerBase
{
    /// <summary>
    /// MVP: Säljarens identitet läses från X-Seller-Id-headern.
    /// Ersätts med Google Workspace-SSO i produktionsfas.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(RecordingUploadResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(
        IFormFile file,
        [FromForm] string sellerEmail,
        [FromForm] bool gdprConsentConfirmed,
        CancellationToken cancellationToken)
    {
        var sellerId = Request.Headers["X-Seller-Id"].FirstOrDefault();
        if (sellerId is null)
            return BadRequest(new { error = "X-Seller-Id header saknas." });

        if (file is null || file.Length == 0)
            return BadRequest(new { error = "Ingen giltig ljudfil bifogad." });

        var result = await recordingService.UploadAsync(
            file, sellerId, sellerEmail, gdprConsentConfirmed, cancellationToken);

        return Accepted(result);
    }
}
