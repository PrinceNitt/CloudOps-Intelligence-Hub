using CloudOps.Domain.Evidence;
using CloudOps.Domain.Investigations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CloudOps.Infrastructure.Persistence.Configurations;

public class EvidenceItemEntityConfiguration : IEntityTypeConfiguration<EvidenceItem>
{
    public void Configure(EntityTypeBuilder<EvidenceItem> builder)
    {
        builder.ToTable("EvidenceItems");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasConversion(
                v => v.Value,
                v => EvidenceId.FromGuid(v));

        builder.Property(e => e.InvestigationId)
            .IsRequired()
            .HasConversion(
                v => v.Value,
                v => InvestigationId.FromGuid(v));

        builder.Property(e => e.Source)
            .IsRequired()
            .HasConversion(
                v => v.Value,
                v => EvidenceSource.FromString(v));

        builder.Property(e => e.Title)
            .IsRequired()
            .HasMaxLength(EvidenceItem.MaxTitleLength);

        builder.Property(e => e.Summary)
            .IsRequired()
            .HasMaxLength(EvidenceItem.MaxSummaryLength);

        builder.Property(e => e.CollectedAt).IsRequired();

        builder.HasOne<Investigation>()
            .WithMany()
            .HasForeignKey(e => e.InvestigationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.InvestigationId);
    }
}
