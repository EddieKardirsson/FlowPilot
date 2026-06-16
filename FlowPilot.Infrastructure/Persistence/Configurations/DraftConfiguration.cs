using FlowPilot.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlowPilot.Infrastructure.Persistence.Configurations;

public class DraftConfiguration : IEntityTypeConfiguration<Draft>
{
    public void Configure(EntityTypeBuilder<Draft> builder)
    {
        builder.HasKey(d => d.Id);
        builder.Property(d => d.SellerId).HasMaxLength(256).IsRequired();
        builder.Property(d => d.PipedriveContactId).HasMaxLength(128);
        builder.Property(d => d.PipedriveDealId).HasMaxLength(128);
        builder.Property(d => d.CrmNote).IsRequired();
        builder.Property(d => d.ReviewedBySellerId).HasMaxLength(256);

        builder.HasMany(d => d.FieldSuggestions)
               .WithOne()
               .HasForeignKey(fs => fs.DraftId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(d => d.SellerId);
        builder.HasIndex(d => d.Status);
    }
}
