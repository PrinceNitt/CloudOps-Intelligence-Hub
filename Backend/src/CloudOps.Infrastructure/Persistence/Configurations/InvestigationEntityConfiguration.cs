using CloudOps.Domain.Incidents;
using CloudOps.Domain.Investigations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CloudOps.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core Fluent API configuration for the <see cref="Investigation"/> aggregate.
/// </summary>
public class InvestigationEntityConfiguration : IEntityTypeConfiguration<Investigation>
{
    public void Configure(EntityTypeBuilder<Investigation> builder)
    {
        builder.ToTable("Investigations");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .HasConversion(
                v => v.Value,
                v => InvestigationId.FromGuid(v));

        builder.Property(i => i.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(i => i.Status)
            .IsRequired()
            .HasConversion(
                v => v.Value,
                v => InvestigationStatus.FromString(v));

        builder.Property(i => i.RelatedIncidentId)
            .HasConversion<Guid?>(
                v => v == null ? (Guid?)null : v.Value,
                v => v == null ? null : IncidentId.FromGuid(v.Value));

        builder.Property(i => i.CreatedAt).IsRequired();

        builder.Property(i => i.UpdatedAt).IsRequired();

        builder.Property(i => i.ResolvedAt);

        builder.HasOne<Incident>()
            .WithMany()
            .HasForeignKey(i => i.RelatedIncidentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => i.RelatedIncidentId);
    }
}
