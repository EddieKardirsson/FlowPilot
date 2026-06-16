using FlowPilot.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowPilot.Infrastructure.Persistence.Configurations;

public class TranscriptConfiguration : IEntityTypeConfiguration<Transcript>
{
    public void Configure(EntityTypeBuilder<Transcript> builder)
    {
        builder.HasKey(t => t.Id);
        builder.Property(t => t.FullText).IsRequired();

        // Segmenten lagras som JSONB-kolumn i PostgreSQL (inga extra JOIN-tabeller)
        builder.OwnsMany(t => t.Segments, seg =>
        {
            seg.ToJson();
            seg.Property(s => s.Speaker).HasMaxLength(64);
            seg.Property(s => s.Text);
        });

        builder.HasIndex(t => t.RecordingId);
        builder.HasIndex(t => t.RetainUntil);
    }
}
