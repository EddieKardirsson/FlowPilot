using FlowPilot.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FlowPilot.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Recording> Recordings => Set<Recording>();
    public DbSet<Transcript> Transcripts => Set<Transcript>();
    public DbSet<Draft> Drafts => Set<Draft>();
    public DbSet<FieldSuggestion> FieldSuggestions => Set<FieldSuggestion>();
    public DbSet<AuditLogEntry> AuditLogEntries => Set<AuditLogEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
