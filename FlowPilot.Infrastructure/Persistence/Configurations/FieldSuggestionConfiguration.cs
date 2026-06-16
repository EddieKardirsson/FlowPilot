using FlowPilot.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowPilot.Infrastructure.Persistence.Configurations;

public class FieldSuggestionConfiguration : IEntityTypeConfiguration<FieldSuggestion>
{
    public void Configure(EntityTypeBuilder<FieldSuggestion> builder)
    {
        builder.HasKey(fs => fs.Id);
        builder.Property(fs => fs.FieldKey).HasMaxLength(128).IsRequired();
        builder.Property(fs => fs.ProposedValue).HasMaxLength(1024).IsRequired();
        builder.Property(fs => fs.CurrentValue).HasMaxLength(1024);
        builder.HasIndex(fs => fs.DraftId);
    }
}
