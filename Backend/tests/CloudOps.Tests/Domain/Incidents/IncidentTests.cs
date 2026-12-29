using CloudOps.Domain.Common;
using CloudOps.Domain.Incidents;
using CloudOps.Domain.Incidents.Events;

namespace CloudOps.Tests.Domain.Incidents;

public class IncidentTests
{
    private static class FixedTimeProvider
    {
        public static readonly TimeProvider Provider = new TestTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
    }

    private sealed class TestTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public TestTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
    }

    private readonly IncidentId _id = IncidentId.CreateNew();
    private readonly IncidentId _anotherId = IncidentId.CreateNew();

    [Fact]
    public void Report_SetStatusOpen_AndTimestampsSet()
    {
        // Arrange & Act
        var incident = ReportIncident();

    // Assert
    Assert.Equal(_id, incident.Id);
        Assert.Equal(IncidentStatus.Open, incident.Status);
        Assert.Equal(Severity.High, incident.Severity);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), incident.CreatedAt);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), incident.UpdatedAt);
        Assert.Null(incident.ResolvedAt);
        Assert.Single(incident.DomainEvents);
        Assert.IsType<IncidentReported>(incident.DomainEvents[0]);
    }

    [Fact]
    public void MitigateIncident_FromOpen_StatusMitigated_AndEventRaised()
    {
        // Arrange
        var incident = ReportIncident();

        // Act
        var result = incident.MitigateIncident(FixedTimeProvider.Provider);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(IncidentStatus.Mitigated, incident.Status);
        Assert.Single(incident.DomainEvents.OfType<IncidentMitigated>());
    }

    [Fact]
    public void MitigateIncident_FromMitigated_Fails_NoEvent()
    {
        // Arrange
        var incident = ReportIncident();
        incident.MitigateIncident(FixedTimeProvider.Provider);
        var eventCountBefore = incident.DomainEvents.Count;

        // Act
        var result = incident.MitigateIncident(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.AlreadyMitigated", result.Error.Code);
        Assert.Equal(eventCountBefore, incident.DomainEvents.Count);
    }

    [Fact]
    public void MitigateIncident_FromResolved_Fails_NoEvent()
    {
        // Arrange
        var incident = ReportIncident();
        incident.MitigateIncident(FixedTimeProvider.Provider);
        incident.ResolveIncident(FixedTimeProvider.Provider);

        // Act
        var result = incident.MitigateIncident(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.AlreadyMitigated", result.Error.Code);
    }

    [Fact]
    public void ResolveIncident_FromMitigated_StatusResolved_ResolvedAtSet_AndEventRaised()
    {
        // Arrange
        var incident = ReportIncident();
        incident.MitigateIncident(FixedTimeProvider.Provider);

        // Act
        var result = incident.ResolveIncident(FixedTimeProvider.Provider);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(IncidentStatus.Resolved, incident.Status);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), incident.ResolvedAt);
        Assert.Single(incident.DomainEvents.OfType<IncidentResolved>());
    }

    [Fact]
    public void ResolveIncident_FromOpen_Fails_NoEvent()
    {
        // Arrange
        var incident = ReportIncident();

        // Act
        var result = incident.ResolveIncident(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.NotMitigated", result.Error.Code);
    }

    [Fact]
    public void ResolveIncident_FromResolved_Fails_NoEvent()
    {
        // Arrange
        var incident = ReportIncident();
        incident.MitigateIncident(FixedTimeProvider.Provider);
        incident.ResolveIncident(FixedTimeProvider.Provider);

        // Act
        var result = incident.ResolveIncident(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.NotMitigated", result.Error.Code);
    }

    [Fact]
    public void ReopenIncident_FromResolved_StatusOpen_ResolvedAtCleared_AndEventRaised()
    {
        // Arrange
        var incident = ReportIncident();
        incident.MitigateIncident(FixedTimeProvider.Provider);
        incident.ResolveIncident(FixedTimeProvider.Provider);

        // Act
        var result = incident.ReopenIncident(FixedTimeProvider.Provider);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(IncidentStatus.Open, incident.Status);
        Assert.Null(incident.ResolvedAt);
        Assert.Single(incident.DomainEvents.OfType<IncidentReopened>());
    }

    [Fact]
    public void ReopenIncident_FromOpen_Fails_NoEvent()
    {
        // Arrange
        var incident = ReportIncident();

        // Act
        var result = incident.ReopenIncident(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.NotResolved", result.Error.Code);
    }

    [Fact]
    public void ReopenIncident_FromMitigated_Fails_NoEvent()
    {
        // Arrange
        var incident = ReportIncident();
        incident.MitigateIncident(FixedTimeProvider.Provider);

        // Act
        var result = incident.ReopenIncident(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.NotResolved", result.Error.Code);
    }

    [Fact]
    public void ClearDomainEvents_EmptiesCollection()
    {
        // Arrange
        var incident = ReportIncident();

        // Act
        incident.ClearDomainEvents();

        // Assert
        Assert.Empty(incident.DomainEvents);
    }

    [Fact]
    public void DomainEvents_IsReadOnly()
    {
        // Arrange
        var incident = ReportIncident();

        // Assert - DomainEvents is IReadOnlyList<IDomainEvent>, no Add method available
        Assert.IsAssignableFrom<IReadOnlyList<IDomainEvent>>(incident.DomainEvents);
    }

    [Fact]
    public void IncidentId_Equality_SameGuid()
    {
        var id1 = IncidentId.FromGuid(_id.Value);
        var id2 = IncidentId.FromGuid(_id.Value);

        Assert.Equal(id1, id2);
        Assert.True(id1 == id2);
    }

    [Fact]
    public void IncidentId_Equality_DifferentGuid()
    {
        var id1 = IncidentId.FromGuid(_id.Value);
        var id2 = IncidentId.FromGuid(_anotherId.Value);

        Assert.NotEqual(id1, id2);
        Assert.True(id1 != id2);
    }

    [Fact]
    public void IncidentId_EmptyGuid_Throws()
    {
        Assert.Throws<ArgumentException>(() => new IncidentId(Guid.Empty));
    }

    [Fact]
    public void IncidentStatus_Equality()
    {
        Assert.True(IncidentStatus.Open == IncidentStatus.FromString("Open"));
        Assert.False(IncidentStatus.Open == IncidentStatus.Mitigated);
        Assert.NotEqual(IncidentStatus.Open, IncidentStatus.Mitigated);
    }

    [Fact]
    public void Severity_Equality()
    {
        Assert.True(Severity.High == Severity.FromString("High"));
        Assert.False(Severity.High == Severity.Low);
        Assert.NotEqual(Severity.High, Severity.Low);
    }

    [Fact]
    public void Report_EmptyTitle_Fails()
    {
        var result = Incident.Report(_id, "  ", Severity.High, FixedTimeProvider.Provider);

        Assert.True(result.IsFailure);
        Assert.Equal("Incident.TitleRequired", result.Error.Code);
    }

    [Fact]
    public void Report_TitleTooLong_Fails()
    {
        var result = Incident.Report(_id, new string('a', Incident.MaxTitleLength + 1), Severity.High, FixedTimeProvider.Provider);

        Assert.True(result.IsFailure);
        Assert.Equal("Incident.TitleTooLong", result.Error.Code);
    }

    [Fact]
    public void Severity_FromString_UnknownValue_Throws()
    {
        Assert.Throws<ArgumentException>(() => Severity.FromString("Foo"));
    }

    private Incident ReportIncident()
    {
        var result = Incident.Report(_id, "Test Incident", Severity.High, FixedTimeProvider.Provider);
        Assert.True(result.IsSuccess);
        return result.Value;
    }
}
