using CloudOps.Domain.Evidence;
using CloudOps.Domain.Incidents;
using CloudOps.Domain.Investigations;
using CloudOps.Domain.Rca;
using CloudOps.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
namespace CloudOps.Infrastructure.Persistence;

/// <summary>
/// Entity Framework Core DbContext for CloudOps Intelligence Hub.
/// Maps the Incident, Investigation, EvidenceItem and RcaReport aggregates
/// to SQL Server tables using Fluent API configurations. The domain layer
/// remains free of EF Core.
/// </summary>
public class CloudOpsDbContext : DbContext
{
    public CloudOpsDbContext(DbContextOptions<CloudOpsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Incident> Incidents { get; set; }
    public DbSet<Investigation> Investigations { get; set; }
    public DbSet<EvidenceItem> EvidenceItems { get; set; }
    public DbSet<RcaReport> RcaReports { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new IncidentEntityConfiguration());
        modelBuilder.ApplyConfiguration(new InvestigationEntityConfiguration());
        modelBuilder.ApplyConfiguration(new EvidenceItemEntityConfiguration());
        modelBuilder.ApplyConfiguration(new RcaReportEntityConfiguration());
    }
}
