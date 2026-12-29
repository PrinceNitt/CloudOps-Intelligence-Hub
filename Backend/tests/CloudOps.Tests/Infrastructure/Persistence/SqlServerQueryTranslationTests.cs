using CloudOps.Domain.Incidents;
using CloudOps.Domain.Investigations;
using CloudOps.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CloudOps.Tests.Infrastructure.Persistence;

/// <summary>
/// Verifies that Investigation and Incident queries translate on the SQL Server
/// provider. These tests compile SQL with ToQueryString and do not need a live
/// database.
/// </summary>
public class SqlServerQueryTranslationTests
{
    [Fact]
    public void InvestigationOrderByIdValue_CannotBeTranslatedBySqlServer()
    {
        using var context = CreateSqlServerContext();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            context.Investigations.OrderBy(i => i.Id.Value).ToQueryString());

        Assert.Contains("could not be translated", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void InvestigationPagedQuery_OrdersByConvertedId_TranslatesForSqlServer()
    {
        using var context = CreateSqlServerContext();

        var sql = context.Investigations
            .OrderByDescending(i => i.CreatedAt)
            .ThenBy(i => i.Id)
            .Skip(0)
            .Take(10)
            .ToQueryString();

        Assert.Contains("ORDER BY", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Id.Value", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void InvestigationGetById_TypedIdComparison_TranslatesForSqlServer()
    {
        using var context = CreateSqlServerContext();
        var id = InvestigationId.FromGuid(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));

        var sql = context.Investigations
            .Where(i => i.Id == id)
            .ToQueryString();

        Assert.Contains("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void InvestigationGetByRelatedIncidentId_TranslatesForSqlServer()
    {
        using var context = CreateSqlServerContext();
        var incidentId = IncidentId.FromGuid(Guid.Parse("11111111-2222-3333-4444-555555555555"));

        var sql = context.Investigations
            .Where(i => i.RelatedIncidentId == incidentId)
            .ToQueryString();

        Assert.Contains("11111111-2222-3333-4444-555555555555", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void IncidentPagedQuery_OrdersByConvertedId_TranslatesForSqlServer()
    {
        using var context = CreateSqlServerContext();

        var sql = context.Incidents
            .OrderByDescending(i => i.CreatedAt)
            .ThenBy(i => i.Id)
            .Skip(0)
            .Take(10)
            .ToQueryString();

        Assert.Contains("ORDER BY", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static CloudOpsDbContext CreateSqlServerContext()
    {
        var options = new DbContextOptionsBuilder<CloudOpsDbContext>()
            .UseSqlServer("Server=localhost;Database=CloudOpsTranslation;TrustServerCertificate=True")
            .Options;
        return new CloudOpsDbContext(options);
    }
}
