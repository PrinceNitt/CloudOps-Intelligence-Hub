using CloudOps.Domain.Investigations;
using CloudOps.Domain.Rca;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CloudOps.Infrastructure.Persistence.Configurations;

public class RcaReportEntityConfiguration : IEntityTypeConfiguration<RcaReport>
{
    public void Configure(EntityTypeBuilder<RcaReport> builder)
    {
        builder.ToTable("RcaReports");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .HasConversion(
                v => v.Value,
                v => RcaReportId.FromGuid(v));

        builder.Property(r => r.InvestigationId)
            .IsRequired()
            .HasConversion(
                v => v.Value,
                v => InvestigationId.FromGuid(v));

        builder.Property(r => r.RootCause)
            .IsRequired()
            .HasMaxLength(RcaReport.MaxRootCauseLength);

        builder.Property(r => r.Summary)
            .IsRequired()
            .HasMaxLength(RcaReport.MaxSummaryLength);

        builder.Property(r => r.Confidence)
            .IsRequired()
            .HasConversion(
                v => v.Value,
                v => RcaConfidence.FromString(v));

        builder.Property(r => r.RecommendedActions)
            .IsRequired()
            .HasMaxLength(RcaReport.MaxRecommendedActionsLength);

        builder.Property(r => r.GeneratedAt).IsRequired();
        builder.Property(r => r.IsApproved).IsRequired();
        builder.Property(r => r.ApprovedAt);

        builder.HasOne<Investigation>()
            .WithMany()
            .HasForeignKey(r => r.InvestigationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => r.InvestigationId);
    }
}
