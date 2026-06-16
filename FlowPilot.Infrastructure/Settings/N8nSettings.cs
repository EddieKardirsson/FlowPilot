namespace FlowPilot.Infrastructure.Settings;

public class N8nSettings
{
    public const string SectionName = "N8n";

    /// <summary>URL till n8n-webhook som triggas när en ny inspelning laddats upp.</summary>
    public required string RecordingUploadedWebhookUrl { get; init; }

    /// <summary>
    /// Delad hemlighet som API:t inkluderar i X-Webhook-Secret när det anropar n8n.
    /// Hämtas från user-secrets, aldrig hårdkodad.
    /// </summary>
    public required string OutboundSecret { get; init; }

    /// <summary>
    /// Hemlighet som n8n skickar i X-N8n-Secret när det postar till /api/drafts/ingest.
    /// API:t verifierar detta för att säkerställa att bara n8n kan posta utkast.
    /// </summary>
    public required string InboundSecret { get; init; }
}
