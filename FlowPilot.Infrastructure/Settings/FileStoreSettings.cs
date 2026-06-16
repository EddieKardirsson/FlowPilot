namespace FlowPilot.Infrastructure.Settings;

public class FileStoreSettings
{
    public const string SectionName = "FileStore";

    /// <summary>Lokal rotmapp för uppladdade ljudfiler.</summary>
    public string BasePath { get; init; } = "uploads";
}
