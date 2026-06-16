namespace FlowPilot.Infrastructure.Settings;

public class AzureOpenAiSettings
{
    public const string SectionName = "AzureOpenAi";

    /// <summary>Azure OpenAI endpoint, t.ex. https://&lt;resource&gt;.openai.azure.com/</summary>
    public required string Endpoint { get; init; }

    /// <summary>API-nyckel – hämtas från user-secrets/miljövariabel, aldrig hårdkodad.</summary>
    public required string ApiKey { get; init; }

    /// <summary>Deployment-namn i Azure OpenAI (t.ex. "gpt-4o").</summary>
    public required string DeploymentName { get; init; }

    /// <summary>API-version, t.ex. "2024-08-01-preview".</summary>
    public string ApiVersion { get; init; } = "2024-08-01-preview";
}
