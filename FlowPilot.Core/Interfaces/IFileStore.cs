namespace FlowPilot.Core.Interfaces;

/// <summary>Abstraherar lagring av uppladdade ljudfiler.</summary>
public interface IFileStore
{
    Task<string> SaveAsync(string fileName, Stream content, CancellationToken cancellationToken = default);
    Task<Stream> OpenAsync(string fileKey, CancellationToken cancellationToken = default);
    Task DeleteAsync(string fileKey, CancellationToken cancellationToken = default);
}
