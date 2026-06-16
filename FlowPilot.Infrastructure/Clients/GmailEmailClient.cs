using FlowPilot.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace FlowPilot.Infrastructure.Clients;

/// <summary>
/// MVP-stub: loggar mejlet utan att faktiskt skicka det.
/// Ersätts med Google Gmail API-implementation i nästa fas.
/// Mejl skickas ALDRIG automatiskt – kräver alltid explicit säljaraction.
/// </summary>
public class GmailEmailClient(ILogger<GmailEmailClient> logger) : IEmailClient
{
    public Task SendAsync(
        string fromAddress,
        string toAddress,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "[STUB] Mejl skulle ha skickats: Från={From}, Till={To}, Ämne={Subject}",
            fromAddress, toAddress, subject);

        return Task.CompletedTask;
    }
}
