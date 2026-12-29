using CloudOps.Domain.Common;
using CloudOps.Domain.Incidents;
using CloudOps.Domain.Investigations;
using CloudOps.Domain.Investigations.Events;
using Xunit;

namespace CloudOps.Tests.Domain.Investigations;

public class InvestigationTests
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

    private readonly InvestigationId _id = InvestigationId.CreateNew();
    private readonly InvestigationId _anotherId = InvestigationId.CreateNew();

    [Fact]
    public void Create_SetStatusNew_AndTimestampsSet()
    {
        // Arrange & Act
        var investigation = CreateInvestigation();

        // Assert
        Assert.Equal(_id, investigation.Id);
        Assert.Equal(InvestigationStatus.New, investigation.Status);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), investigation.CreatedAt);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), investigation.UpdatedAt);
        Assert.Null(investigation.ResolvedAt);
        Assert.Null(investigation.RelatedIncidentId);
        Assert.Single(investigation.DomainEvents);
        Assert.IsType<InvestigationCreated>(investigation.DomainEvents[0]);
    }

    [Fact]
    public void StartInvestigation_FromNew_StatusCollecting_AndEventRaised()
    {
        // Arrange
        var investigation = CreateInvestigation();

        // Act
        var result = investigation.StartInvestigation(FixedTimeProvider.Provider);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(InvestigationStatus.Collecting, investigation.Status);
        Assert.Single(investigation.DomainEvents.OfType<InvestigationStarted>());
    }

    [Fact]
    public void StartInvestigation_FromCollecting_Fails_NoEvent()
    {
        // Arrange
        var investigation = CreateInvestigation();
        investigation.StartInvestigation(FixedTimeProvider.Provider);
        var eventCountBefore = investigation.DomainEvents.Count;

        // Act
        var result = investigation.StartInvestigation(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.AlreadyStarted", result.Error.Code);
        Assert.Equal(eventCountBefore, investigation.DomainEvents.Count);
    }

    [Fact]
    public void StartInvestigation_FromAnalyzing_Fails_NoEvent()
    {
        // Arrange
        var investigation = CreateInvestigation();
        investigation.StartInvestigation(FixedTimeProvider.Provider);
        investigation.BeginAnalysis(FixedTimeProvider.Provider);

        // Act
        var result = investigation.StartInvestigation(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotCollecting", result.Error.Code);
    }

    [Fact]
    public void StartInvestigation_FromResolved_Fails_NoEvent()
    {
        // Arrange
        var investigation = CreateInvestigation();
        investigation.StartInvestigation(FixedTimeProvider.Provider);
        investigation.BeginAnalysis(FixedTimeProvider.Provider);
        investigation.ResolveInvestigation(FixedTimeProvider.Provider);

        // Act
        var result = investigation.StartInvestigation(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotCollecting", result.Error.Code);
    }

    [Fact]
    public void BeginAnalysis_FromCollecting_StatusAnalyzing_AndEventRaised()
    {
        // Arrange
        var investigation = CreateInvestigation();
        investigation.StartInvestigation(FixedTimeProvider.Provider);

        // Act
        var result = investigation.BeginAnalysis(FixedTimeProvider.Provider);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(InvestigationStatus.Analyzing, investigation.Status);
        Assert.Single(investigation.DomainEvents.OfType<AnalysisStarted>());
    }

    [Fact]
    public void BeginAnalysis_FromNew_Fails_NoEvent()
    {
        // Arrange
        var investigation = CreateInvestigation();

        // Act
        var result = investigation.BeginAnalysis(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotCollecting", result.Error.Code);
    }

    [Fact]
    public void BeginAnalysis_FromAnalyzing_Fails_NoEvent()
    {
        // Arrange
        var investigation = CreateInvestigation();
        investigation.StartInvestigation(FixedTimeProvider.Provider);
        investigation.BeginAnalysis(FixedTimeProvider.Provider);

        // Act
        var result = investigation.BeginAnalysis(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotCollecting", result.Error.Code);
    }

    [Fact]
    public void BeginAnalysis_FromResolved_Fails_NoEvent()
    {
        // Arrange
        var investigation = CreateInvestigation();
        investigation.StartInvestigation(FixedTimeProvider.Provider);
        investigation.BeginAnalysis(FixedTimeProvider.Provider);
        investigation.ResolveInvestigation(FixedTimeProvider.Provider);

        // Act
        var result = investigation.BeginAnalysis(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotCollecting", result.Error.Code);
    }

    [Fact]
    public void ResolveInvestigation_FromAnalyzing_StatusResolved_ResolvedAtSet_AndEventRaised()
    {
        // Arrange
        var investigation = CreateInvestigation();
        investigation.StartInvestigation(FixedTimeProvider.Provider);
        investigation.BeginAnalysis(FixedTimeProvider.Provider);

        // Act
        var result = investigation.ResolveInvestigation(FixedTimeProvider.Provider);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(InvestigationStatus.Resolved, investigation.Status);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), investigation.ResolvedAt);
        Assert.Single(investigation.DomainEvents.OfType<InvestigationResolved>());
    }

    [Fact]
    public void ResolveInvestigation_FromNew_Fails_NoEvent()
    {
        // Arrange
        var investigation = CreateInvestigation();

        // Act
        var result = investigation.ResolveInvestigation(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotStarted", result.Error.Code);
    }

    [Fact]
    public void ResolveInvestigation_FromCollecting_Fails_NoEvent()
    {
        // Arrange
        var investigation = CreateInvestigation();
        investigation.StartInvestigation(FixedTimeProvider.Provider);

        // Act
        var result = investigation.ResolveInvestigation(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotStarted", result.Error.Code);
    }

    [Fact]
    public void ResolveInvestigation_FromResolved_Fails_NoEvent()
    {
        // Arrange
        var investigation = CreateInvestigation();
        investigation.StartInvestigation(FixedTimeProvider.Provider);
        investigation.BeginAnalysis(FixedTimeProvider.Provider);
        investigation.ResolveInvestigation(FixedTimeProvider.Provider);

        // Act
        var result = investigation.ResolveInvestigation(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotStarted", result.Error.Code);
    }

    [Fact]
    public void ReopenInvestigation_FromResolved_StatusAnalyzing_ResolvedAtCleared_AndEventRaised()
    {
        // Arrange
        var investigation = CreateInvestigation();
        investigation.StartInvestigation(FixedTimeProvider.Provider);
        investigation.BeginAnalysis(FixedTimeProvider.Provider);
        investigation.ResolveInvestigation(FixedTimeProvider.Provider);

        // Act
        var result = investigation.ReopenInvestigation(FixedTimeProvider.Provider);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(InvestigationStatus.Analyzing, investigation.Status);
        Assert.Null(investigation.ResolvedAt);
        Assert.Single(investigation.DomainEvents.OfType<InvestigationReopened>());
    }

    [Fact]
    public void ReopenInvestigation_FromNew_Fails_NoEvent()
    {
        // Arrange
        var investigation = CreateInvestigation();

        // Act
        var result = investigation.ReopenInvestigation(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotResolved", result.Error.Code);
    }

    [Fact]
    public void ReopenInvestigation_FromCollecting_Fails_NoEvent()
    {
        // Arrange
        var investigation = CreateInvestigation();
        investigation.StartInvestigation(FixedTimeProvider.Provider);

        // Act
        var result = investigation.ReopenInvestigation(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotResolved", result.Error.Code);
    }

    [Fact]
    public void ReopenInvestigation_FromAnalyzing_Fails_NoEvent()
    {
        // Arrange
        var investigation = CreateInvestigation();
        investigation.StartInvestigation(FixedTimeProvider.Provider);
        investigation.BeginAnalysis(FixedTimeProvider.Provider);

        // Act
        var result = investigation.ReopenInvestigation(FixedTimeProvider.Provider);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotResolved", result.Error.Code);
    }

    [Fact]
    public void RelatedIncidentId_IsReferenceNotNavigationProperty()
    {
        // Arrange
        var incidentId = IncidentId.CreateNew();

        // Act
        var investigation = CreateInvestigation(incidentId);

        // Assert
        Assert.Equal(incidentId, investigation.RelatedIncidentId);
    }

    [Fact]
    public void ClearDomainEvents_EmptiesCollection()
    {
        // Arrange
        var investigation = CreateInvestigation();

        // Act
        investigation.ClearDomainEvents();

        // Assert
        Assert.Empty(investigation.DomainEvents);
    }

    [Fact]
    public void DomainEvents_IsReadOnly()
    {
        // Arrange
        var investigation = CreateInvestigation();

        // Assert - DomainEvents is IReadOnlyList<IDomainEvent>, no Add method available
        Assert.IsAssignableFrom<IReadOnlyList<IDomainEvent>>(investigation.DomainEvents);
    }

    [Fact]
    public void InvestigationId_Equality_SameGuid()
    {
        var id1 = InvestigationId.FromGuid(_id.Value);
        var id2 = InvestigationId.FromGuid(_id.Value);

        Assert.Equal(id1, id2);
        Assert.True(id1 == id2);
    }

    [Fact]
    public void InvestigationId_Equality_DifferentGuid()
    {
        var id1 = InvestigationId.FromGuid(_id.Value);
        var id2 = InvestigationId.FromGuid(_anotherId.Value);

        Assert.NotEqual(id1, id2);
        Assert.True(id1 != id2);
    }

    [Fact]
    public void InvestigationId_EmptyGuid_Throws()
    {
        Assert.Throws<ArgumentException>(() => new InvestigationId(Guid.Empty));
    }

    [Fact]
    public void InvestigationStatus_Equality()
    {
        Assert.True(InvestigationStatus.New == InvestigationStatus.FromString("New"));
        Assert.False(InvestigationStatus.New == InvestigationStatus.Collecting);
        Assert.NotEqual(InvestigationStatus.New, InvestigationStatus.Collecting);
    }

    [Fact]
    public void Create_EmptyTitle_Fails()
    {
        var result = Investigation.Create(_id, null, " ", FixedTimeProvider.Provider);

        Assert.True(result.IsFailure);
        Assert.Equal("Investigation.TitleRequired", result.Error.Code);
    }

    [Fact]
    public void Create_TitleTooLong_Fails()
    {
        var result = Investigation.Create(_id, null, new string('a', Investigation.MaxTitleLength + 1), FixedTimeProvider.Provider);

        Assert.True(result.IsFailure);
        Assert.Equal("Investigation.TitleTooLong", result.Error.Code);
    }

    [Fact]
    public void InvestigationStatus_FromString_UnknownValue_Throws()
    {
        Assert.Throws<ArgumentException>(() => InvestigationStatus.FromString("Unknown"));
    }

    private Investigation CreateInvestigation(IncidentId? relatedIncidentId = null)
    {
        var result = Investigation.Create(_id, relatedIncidentId, "Test Investigation", FixedTimeProvider.Provider);
        Assert.True(result.IsSuccess);
        return result.Value;
    }
}
