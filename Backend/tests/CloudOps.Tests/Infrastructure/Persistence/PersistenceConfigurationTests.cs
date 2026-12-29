using CloudOps.Domain.Evidence;
using CloudOps.Domain.Incidents;
using CloudOps.Domain.Investigations;
using CloudOps.Domain.Rca;
using CloudOps.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CloudOps.Tests.Infrastructure.Persistence;

public class PersistenceConfigurationTests
{
    private static CloudOpsDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<CloudOpsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new CloudOpsDbContext(options);
    }

    [Fact]
    public void IncidentsTable_HasExpectedColumnsAndConstraints()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var entityType = context.Model.FindEntityType(typeof(Incident));

        // Assert
        Assert.NotNull(entityType);
        Assert.Equal("Incidents", entityType.GetTableName());
        Assert.Contains(entityType.FindPrimaryKey()!.Properties, p => p.Name == "Id");

        var idProperty = entityType.FindProperty(nameof(Incident.Id));
        var titleProperty = entityType.FindProperty(nameof(Incident.Title));
        var severityProperty = entityType.FindProperty(nameof(Incident.Severity));
        var statusProperty = entityType.FindProperty(nameof(Incident.Status));
        var createdAtProperty = entityType.FindProperty(nameof(Incident.CreatedAt));
        var updatedAtProperty = entityType.FindProperty(nameof(Incident.UpdatedAt));
        var resolvedAtProperty = entityType.FindProperty(nameof(Incident.ResolvedAt));

        Assert.NotNull(idProperty);
        Assert.NotNull(titleProperty);
        Assert.NotNull(severityProperty);
        Assert.NotNull(statusProperty);
        Assert.NotNull(createdAtProperty);
        Assert.NotNull(updatedAtProperty);
        Assert.NotNull(resolvedAtProperty);

        Assert.False(titleProperty.IsNullable);
        Assert.False(severityProperty.IsNullable);
        Assert.False(statusProperty.IsNullable);
        Assert.False(createdAtProperty.IsNullable);
        Assert.False(updatedAtProperty.IsNullable);
        Assert.True(resolvedAtProperty.IsNullable);
    }

    [Fact]
    public void InvestigationsTable_HasExpectedColumnsAndOptionalRelatedIncident()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var entityType = context.Model.FindEntityType(typeof(Investigation));

        // Assert
        Assert.NotNull(entityType);
        Assert.Equal("Investigations", entityType.GetTableName());

        var relatedIncidentProperty = entityType.FindProperty(nameof(Investigation.RelatedIncidentId));
        var statusProperty = entityType.FindProperty(nameof(Investigation.Status));
        var titleProperty = entityType.FindProperty(nameof(Investigation.Title));

        Assert.NotNull(relatedIncidentProperty);
        Assert.NotNull(statusProperty);
        Assert.NotNull(titleProperty);

        // RelatedIncidentId is optional (nullable) - investigation need not be linked to an incident
        Assert.True(relatedIncidentProperty.IsNullable);
        Assert.False(statusProperty.IsNullable);
        Assert.False(titleProperty.IsNullable);

        // Foreign key relationship exists with Restrict delete behavior
        var foreignKeys = entityType.GetForeignKeys().ToList();
        Assert.Single(foreignKeys);
        Assert.Equal(nameof(Incident.Id), foreignKeys[0].PrincipalKey.Properties.First().Name);
        Assert.Equal(DeleteBehavior.Restrict, foreignKeys[0].DeleteBehavior);

        // Index exists on RelatedIncidentId
        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Contains(relatedIncidentProperty));
    }

    [Fact]
    public void StatusAndSeverityStoredAsStrings()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var incidentEntity = context.Model.FindEntityType(typeof(Incident));
        var investigationEntity = context.Model.FindEntityType(typeof(Investigation));

        // Assert
        var severityProperty = incidentEntity!.FindProperty(nameof(Incident.Severity));
        var statusProperty = incidentEntity!.FindProperty(nameof(Incident.Status));
        var investigationStatusProperty = investigationEntity!.FindProperty(nameof(Investigation.Status));

        // Value converters are configured so these are stored as strings in the database
        Assert.NotNull(severityProperty!.GetValueConverter());
        Assert.NotNull(statusProperty!.GetValueConverter());
        Assert.NotNull(investigationStatusProperty!.GetValueConverter());
    }

    [Fact]
    public void EvidenceItemsTable_HasExpectedColumnsAndConstraints()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var entityType = context.Model.FindEntityType(typeof(EvidenceItem));

        // Assert
        Assert.NotNull(entityType);
        Assert.Equal("EvidenceItems", entityType.GetTableName());
        Assert.Contains(entityType.FindPrimaryKey()!.Properties, p => p.Name == "Id");

        var investigationIdProperty = entityType.FindProperty(nameof(EvidenceItem.InvestigationId));
        var sourceProperty = entityType.FindProperty(nameof(EvidenceItem.Source));
        var titleProperty = entityType.FindProperty(nameof(EvidenceItem.Title));
        var summaryProperty = entityType.FindProperty(nameof(EvidenceItem.Summary));
        var collectedAtProperty = entityType.FindProperty(nameof(EvidenceItem.CollectedAt));

        Assert.NotNull(investigationIdProperty);
        Assert.NotNull(sourceProperty);
        Assert.NotNull(titleProperty);
        Assert.NotNull(summaryProperty);
        Assert.NotNull(collectedAtProperty);

        Assert.False(investigationIdProperty!.IsNullable);
        Assert.False(sourceProperty!.IsNullable);
        Assert.False(titleProperty!.IsNullable);
        Assert.False(summaryProperty!.IsNullable);
        Assert.False(collectedAtProperty!.IsNullable);

        // Value converter is configured so Source is stored as a string in the database
        Assert.NotNull(sourceProperty!.GetValueConverter());

        // Foreign key relationship exists with Restrict delete behavior
        var foreignKeys = entityType.GetForeignKeys().ToList();
        Assert.Single(foreignKeys);
        Assert.Equal(nameof(Investigation.Id), foreignKeys[0].PrincipalKey.Properties.First().Name);
        Assert.Equal(DeleteBehavior.Restrict, foreignKeys[0].DeleteBehavior);

        // Index exists on InvestigationId
        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Contains(investigationIdProperty));
    }

    [Fact]
    public void RcaReportsTable_HasExpectedColumnsAndConstraints()
    {
        // Arrange
        using var context = CreateContext();

        // Act
        var entityType = context.Model.FindEntityType(typeof(RcaReport));

        // Assert
        Assert.NotNull(entityType);
        Assert.Equal("RcaReports", entityType.GetTableName());
        Assert.Contains(entityType.FindPrimaryKey()!.Properties, p => p.Name == "Id");

        var investigationIdProperty = entityType.FindProperty(nameof(RcaReport.InvestigationId));
        var rootCauseProperty = entityType.FindProperty(nameof(RcaReport.RootCause));
        var summaryProperty = entityType.FindProperty(nameof(RcaReport.Summary));
        var confidenceProperty = entityType.FindProperty(nameof(RcaReport.Confidence));
        var recommendedActionsProperty = entityType.FindProperty(nameof(RcaReport.RecommendedActions));
        var generatedAtProperty = entityType.FindProperty(nameof(RcaReport.GeneratedAt));
        var isApprovedProperty = entityType.FindProperty(nameof(RcaReport.IsApproved));
        var approvedAtProperty = entityType.FindProperty(nameof(RcaReport.ApprovedAt));

        Assert.NotNull(investigationIdProperty);
        Assert.NotNull(rootCauseProperty);
        Assert.NotNull(summaryProperty);
        Assert.NotNull(confidenceProperty);
        Assert.NotNull(recommendedActionsProperty);
        Assert.NotNull(generatedAtProperty);
        Assert.NotNull(isApprovedProperty);
        Assert.NotNull(approvedAtProperty);

        Assert.False(investigationIdProperty!.IsNullable);
        Assert.False(rootCauseProperty!.IsNullable);
        Assert.False(summaryProperty!.IsNullable);
        Assert.False(confidenceProperty!.IsNullable);
        Assert.False(recommendedActionsProperty!.IsNullable);
        Assert.False(generatedAtProperty!.IsNullable);
        Assert.False(isApprovedProperty!.IsNullable);
        Assert.True(approvedAtProperty!.IsNullable);

        // Value converter is configured so Confidence is stored as a string in the database
        Assert.NotNull(confidenceProperty!.GetValueConverter());

        // Foreign key relationship exists with Restrict delete behavior
        var foreignKeys = entityType.GetForeignKeys().ToList();
        Assert.Single(foreignKeys);
        Assert.Equal(nameof(Investigation.Id), foreignKeys[0].PrincipalKey.Properties.First().Name);
        Assert.Equal(DeleteBehavior.Restrict, foreignKeys[0].DeleteBehavior);

        // Index exists on InvestigationId
        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Contains(investigationIdProperty));
    }
}
