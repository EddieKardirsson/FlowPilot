namespace FlowPilot.Infrastructure.Settings;

public class WhisperSettings
{
    public const string SectionName = "Whisper";

    /// <summary>Bas-URL till faster-whisper HTTP-server, t.ex. http://localhost:9000</summary>
    public required string BaseUrl { get; init; }

    /// <summary>Antal dagars lagringstid för transkript (dataminimering).</summary>
    public int RetentionDays { get; init; } = 30;
}
