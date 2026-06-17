using FlowPilot.Core.Interfaces;
using FlowPilot.Infrastructure.Clients;
using FlowPilot.Infrastructure.Persistence;
using FlowPilot.Infrastructure.Persistence.Repositories;
using FlowPilot.Infrastructure.Settings;
using Microsoft.Extensions.Logging;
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
        var connStr   = configuration.GetConnectionString("DefaultConnection") ?? "";
        var demoMode  = configuration.GetValue<bool>("DemoMode");

        // Databas – SQLite i demo/dev, PostgreSQL i produktion
        services.AddDbContext<AppDbContext>(options =>
        {
            if (demoMode || connStr.Contains(".db", StringComparison.OrdinalIgnoreCase))
                options.UseSqlite(connStr);
            else
                options.UseNpgsql(connStr);
        });

        // Repositories
        services.AddScoped<IDraftRepository, DraftRepository>();
        services.AddScoped<IAuditLog, AuditLogRepository>();
        services.AddScoped<IRecordingRepository, RecordingRepository>();
        services.AddScoped<ITranscriptRepository, TranscriptRepository>();

        // Settings
        services.Configure<WhisperSettings>(configuration.GetSection(WhisperSettings.SectionName));
        services.Configure<AzureOpenAiSettings>(configuration.GetSection(AzureOpenAiSettings.SectionName));
        services.Configure<PipedriveSettings>(configuration.GetSection(PipedriveSettings.SectionName));
        services.Configure<FileStoreSettings>(configuration.GetSection(FileStoreSettings.SectionName));
        services.Configure<N8nSettings>(configuration.GetSection(N8nSettings.SectionName));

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

        // CRM-klient: DemoCrmClient loggar lokalt, PipedriveClient anropar Pipedrive REST
        if (demoMode)
            services.AddScoped<ICrmClient, DemoCrmClient>();
        else
            services.AddHttpClient<ICrmClient, PipedriveClient>();

        // n8n-utgående HTTP-klient (named client, används av RecordingService)
        services.AddHttpClient("n8n");

        // Övriga tjänster
        services.AddScoped<IEmailClient, GmailEmailClient>();
        services.AddScoped<IFileStore, LocalFileStore>();

        return services;
    }
}
