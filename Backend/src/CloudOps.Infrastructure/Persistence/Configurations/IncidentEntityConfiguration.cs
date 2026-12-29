using CloudOps.Domain.Incidents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CloudOps.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core Fluent API configuration for the <see cref="Incident"/> aggregate.
/// </summary>
public class IncidentEntityConfiguration : IEntityTypeConfiguration<Incident>
{
    public void Configure(EntityTypeBuilder<Incident> builder)
    {
        builder.ToTable("Incidents");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .HasConversion(
                v => v.Value,
                v => IncidentId.FromGuid(v));

        builder.Property(i => i.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(i => i.Severity)
            .IsRequired()
            .HasConversion(
                v => v.Value,
                v => Severity.FromString(v));

        builder.Property(i => i.Status)
            .IsRequired()
            .HasConversion(
                v => v.Value,
                v => IncidentStatus.FromString(v));

        builder.Property(i => i.CreatedAt).IsRequired();

        builder.Property(i => i.UpdatedAt).IsRequired();

        builder.Property(i => i.ResolvedAt);
    }
}
