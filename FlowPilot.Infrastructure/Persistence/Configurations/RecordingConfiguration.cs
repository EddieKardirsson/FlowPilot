using FlowPilot.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowPilot.Infrastructure.Persistence.Configurations;

public class RecordingConfiguration : IEntityTypeConfiguration<Recording>
{
    public void Configure(EntityTypeBuilder<Recording> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.FileName).HasMaxLength(512).IsRequired();
        builder.Property(r => r.UploaderSellerId).HasMaxLength(256).IsRequired();
        builder.Property(r => r.UploaderEmail).HasMaxLength(256).IsRequired();
        builder.Property(r => r.FailureReason).HasMaxLength(2048);
        builder.HasIndex(r => r.UploaderEmail);
    }
}
