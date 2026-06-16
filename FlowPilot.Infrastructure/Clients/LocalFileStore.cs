using FlowPilot.Core.Interfaces;
using FlowPilot.Infrastructure.Settings;
using Microsoft.Extensions.Options;

namespace FlowPilot.Infrastructure.Clients;

/// <summary>Lagrar uppladdade ljudfiler på lokal disk (MVP). Ersätts med blob storage i produktion.</summary>
public class LocalFileStore(IOptions<FileStoreSettings> settings) : IFileStore
{
    private readonly string _basePath = settings.Value.BasePath;

    public async Task<string> SaveAsync(string fileName, Stream content, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_basePath);
        var key = $"{Guid.NewGuid():N}_{Path.GetFileName(fileName)}";
        var fullPath = Path.Combine(_basePath, key);
        await using var fs = File.Create(fullPath);
        await content.CopyToAsync(fs, cancellationToken);
        return key;
    }

    public Task<Stream> OpenAsync(string fileKey, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.Combine(_basePath, fileKey);
        Stream stream = File.OpenRead(fullPath);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string fileKey, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.Combine(_basePath, fileKey);
        if (File.Exists(fullPath))
            File.Delete(fullPath);
        return Task.CompletedTask;
    }
}
