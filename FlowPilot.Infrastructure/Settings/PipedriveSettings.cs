namespace FlowPilot.Infrastructure.Settings;

public class PipedriveSettings
{
    public const string SectionName = "Pipedrive";

    /// <summary>Pipedrive API-token – hämtas från user-secrets/miljövariabel.</summary>
    public required string ApiToken { get; init; }

    /// <summary>Bas-URL, normalt https://api.pipedrive.com/v1</summary>
    public string BaseUrl { get; init; } = "https://api.pipedrive.com/v1";
}
