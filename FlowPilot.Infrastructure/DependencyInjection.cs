using FlowPilot.Core.Interfaces;
using FlowPilot.Infrastructure.Clients;
using FlowPilot.Infrastructure.Persistence;
using FlowPilot.Infrastructure.Persistence.Repositories;
using FlowPilot.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FlowPilot.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Databas
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        // Repositories
        services.AddScoped<IDraftRepository, DraftRepository>();
        services.AddScoped<IAuditLog, AuditLogRepository>();

        // Settings
        services.Configure<WhisperSettings>(configuration.GetSection(WhisperSettings.SectionName));
        services.Configure<AzureOpenAiSettings>(configuration.GetSection(AzureOpenAiSettings.SectionName));
        services.Configure<PipedriveSettings>(configuration.GetSection(PipedriveSettings.SectionName));
        services.Configure<FileStoreSettings>(configuration.GetSection(FileStoreSettings.SectionName));

        // HTTP-klienter
        services.AddHttpClient<ITranscriptionClient, FasterWhisperClient>((sp, client) =>
        {
            var settings = configuration
                .GetSection(WhisperSettings.SectionName)
                .Get<WhisperSettings>();
            if (settings?.BaseUrl is { } url)
                client.BaseAddress = new Uri(url);
        });

        services.AddHttpClient<ILlmClient, AzureOpenAiLlmClient>();
        services.AddHttpClient<ICrmClient, PipedriveClient>();

        // Övriga tjänster
        services.AddScoped<IEmailClient, GmailEmailClient>();
        services.AddScoped<IFileStore, LocalFileStore>();

        return services;
    }
}
