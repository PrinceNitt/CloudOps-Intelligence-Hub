using CloudOps.Application.Dtos;
using Microsoft.Extensions.Logging.Abstractions;
using CloudOps.Application.Interfaces;
using CloudOps.Application.Services;
using CloudOps.Domain.Incidents;
using CloudOps.Domain.Investigations;
using CloudOps.Infrastructure.Persistence;
using CloudOps.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CloudOps.Tests.Application.Services;

public class InvestigationServiceTests : IDisposable
{
    private readonly CloudOpsDbContext _context;
    private readonly IInvestigationService _service;

    public InvestigationServiceTests()
    {
        var options = new DbContextOptionsBuilder<CloudOpsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new CloudOpsDbContext(options);
        _context.Database.EnsureCreated();

        var timeProvider = new TestTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var investigationRepository = new InvestigationRepository(_context);
        var incidentRepository = new IncidentRepository(_context);
        var unitOfWork = new UnitOfWork(_context);
        _service = new InvestigationService(
            investigationRepository,
            incidentRepository,
            unitOfWork,
            timeProvider,
            NullLogger<InvestigationService>.Instance);
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task CreateInvestigation_ValidRequest_CreatesNewInvestigation()
    {
        // Arrange
        var request = new CreateInvestigationRequest("Test Investigation", null);

        // Act
        var result = await _service.CreateInvestigationAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("Test Investigation", result.Value.Title);
        Assert.Equal("New", result.Value.Status);
        Assert.Null(result.Value.RelatedIncidentId);
        Assert.Null(result.Value.ResolvedAt);
    }

    [Fact]
    public async Task CreateInvestigation_WithRelatedIncidentId_SetsRelatedIncidentId()
    {
        // Arrange
        var incident = Incident.Report(
            IncidentId.CreateNew(),
            "Related Incident",
            Severity.High,
            new TestTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))).Value;
        _context.Incidents.Add(incident);
        _context.SaveChanges();
        var relatedIncidentId = incident.Id.Value;
        var request = new CreateInvestigationRequest("Related Investigation", relatedIncidentId);

        // Act
        var result = await _service.CreateInvestigationAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(relatedIncidentId, result.Value!.RelatedIncidentId);
    }

    [Fact]
    public async Task CreateInvestigation_EmptyTitle_Fails()
    {
        // Arrange
        var request = new CreateInvestigationRequest(string.Empty, null);

        // Act
        var result = await _service.CreateInvestigationAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.TitleRequired", result.Error.Code);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task CreateInvestigation_TitleTooLong_Fails()
    {
        var request = new CreateInvestigationRequest(new string('a', Investigation.MaxTitleLength + 1), null);

        var result = await _service.CreateInvestigationAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.TitleTooLong", result.Error.Code);
    }

    [Fact]
    public async Task CreateInvestigation_UnknownRelatedIncident_Fails()
    {
        var request = new CreateInvestigationRequest("Related Investigation", Guid.NewGuid());

        var result = await _service.CreateInvestigationAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.RelatedIncidentNotFound", result.Error.Code);
    }

    [Fact]
    public async Task CreateInvestigation_EmptyRelatedIncidentId_Fails()
    {
        var request = new CreateInvestigationRequest("Related Investigation", Guid.Empty);

        var result = await _service.CreateInvestigationAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Error", result.Error.Code);
        Assert.Equal("RelatedIncidentId cannot be empty.", result.Error.Message);
    }

    [Fact]
    public async Task StartInvestigation_NewInvestigation_TransitionsToCollecting()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));

        // Act
        var result = await _service.StartInvestigationAsync(created.Value!.Id);

        // Assert
        Assert.True(result.IsSuccess);
        var dto = await _service.GetInvestigationByIdAsync(created.Value.Id);
        Assert.Equal("Collecting", dto.Value!.Status);
    }

    [Fact]
    public async Task StartInvestigation_AlreadyCollecting_ReturnsAlreadyStarted()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));
        await _service.StartInvestigationAsync(created.Value!.Id);

        // Act
        var result = await _service.StartInvestigationAsync(created.Value.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.AlreadyStarted", result.Error.Code);
    }

    [Fact]
    public async Task StartInvestigation_FromAnalyzingState_ReturnsNotCollecting()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));
        await _service.StartInvestigationAsync(created.Value!.Id);
        await _service.BeginAnalysisAsync(created.Value.Id);

        // Act
        var result = await _service.StartInvestigationAsync(created.Value.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotCollecting", result.Error.Code);
    }

    [Fact]
    public async Task StartInvestigation_FromResolvedState_ReturnsNotCollecting()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));
        await _service.StartInvestigationAsync(created.Value!.Id);
        await _service.BeginAnalysisAsync(created.Value.Id);
        await _service.ResolveInvestigationAsync(created.Value.Id);

        // Act
        var result = await _service.StartInvestigationAsync(created.Value.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotCollecting", result.Error.Code);
    }

    [Fact]
    public async Task StartInvestigation_NotFound_Fails()
    {
        // Act
        var result = await _service.StartInvestigationAsync(Guid.NewGuid());

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task BeginAnalysis_CollectingInvestigation_TransitionsToAnalyzing()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));
        await _service.StartInvestigationAsync(created.Value!.Id);

        // Act
        var result = await _service.BeginAnalysisAsync(created.Value.Id);

        // Assert
        Assert.True(result.IsSuccess);
        var dto = await _service.GetInvestigationByIdAsync(created.Value.Id);
        Assert.Equal("Analyzing", dto.Value!.Status);
    }

    [Fact]
    public async Task BeginAnalysis_FromNewState_ReturnsNotCollecting()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));

        // Act
        var result = await _service.BeginAnalysisAsync(created.Value!.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotCollecting", result.Error.Code);
    }

    [Fact]
    public async Task BeginAnalysis_FromAnalyzingState_ReturnsNotCollecting()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));
        await _service.StartInvestigationAsync(created.Value!.Id);
        await _service.BeginAnalysisAsync(created.Value.Id);

        // Act
        var result = await _service.BeginAnalysisAsync(created.Value.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotCollecting", result.Error.Code);
    }

    [Fact]
    public async Task BeginAnalysis_FromResolvedState_ReturnsNotCollecting()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));
        await _service.StartInvestigationAsync(created.Value!.Id);
        await _service.BeginAnalysisAsync(created.Value.Id);
        await _service.ResolveInvestigationAsync(created.Value.Id);

        // Act
        var result = await _service.BeginAnalysisAsync(created.Value.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotCollecting", result.Error.Code);
    }

    [Fact]
    public async Task BeginAnalysis_NotFound_Fails()
    {
        // Act
        var result = await _service.BeginAnalysisAsync(Guid.NewGuid());

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task ResolveInvestigation_AnalyzingInvestigation_TransitionsToResolved()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));
        await _service.StartInvestigationAsync(created.Value!.Id);
        await _service.BeginAnalysisAsync(created.Value.Id);

        // Act
        var result = await _service.ResolveInvestigationAsync(created.Value.Id);

        // Assert
        Assert.True(result.IsSuccess);
        var dto = await _service.GetInvestigationByIdAsync(created.Value.Id);
        Assert.Equal("Resolved", dto.Value!.Status);
        Assert.NotNull(dto.Value.ResolvedAt);
    }

    [Fact]
    public async Task ResolveInvestigation_FromNewState_ReturnsNotCollecting()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));

        // Act
        var result = await _service.ResolveInvestigationAsync(created.Value!.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotStarted", result.Error.Code);
    }

    [Fact]
    public async Task ResolveInvestigation_FromCollectingState_ReturnsNotStarted()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));
        await _service.StartInvestigationAsync(created.Value!.Id);

        // Act
        var result = await _service.ResolveInvestigationAsync(created.Value.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotStarted", result.Error.Code);
    }

    [Fact]
    public async Task ResolveInvestigation_FromResolvedState_ReturnsNotStarted()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));
        await _service.StartInvestigationAsync(created.Value!.Id);
        await _service.BeginAnalysisAsync(created.Value.Id);
        await _service.ResolveInvestigationAsync(created.Value.Id);

        // Act
        var result = await _service.ResolveInvestigationAsync(created.Value.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotStarted", result.Error.Code);
    }

    [Fact]
    public async Task ResolveInvestigation_NotFound_Fails()
    {
        // Act
        var result = await _service.ResolveInvestigationAsync(Guid.NewGuid());

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task ReopenInvestigation_ResolvedInvestigation_TransitionsToAnalyzing()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));
        await _service.StartInvestigationAsync(created.Value!.Id);
        await _service.BeginAnalysisAsync(created.Value.Id);
        await _service.ResolveInvestigationAsync(created.Value.Id);

        // Act
        var result = await _service.ReopenInvestigationAsync(created.Value.Id);

        // Assert
        Assert.True(result.IsSuccess);
        var dto = await _service.GetInvestigationByIdAsync(created.Value.Id);
        Assert.Equal("Analyzing", dto.Value!.Status);
        Assert.Null(dto.Value.ResolvedAt);
    }

    [Fact]
    public async Task ReopenInvestigation_FromNewState_ReturnsNotResolved()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));

        // Act
        var result = await _service.ReopenInvestigationAsync(created.Value!.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotResolved", result.Error.Code);
    }

    [Fact]
    public async Task ReopenInvestigation_FromCollectingState_ReturnsNotResolved()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));
        await _service.StartInvestigationAsync(created.Value!.Id);

        // Act
        var result = await _service.ReopenInvestigationAsync(created.Value.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotResolved", result.Error.Code);
    }

    [Fact]
    public async Task ReopenInvestigation_FromAnalyzingState_ReturnsNotResolved()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));
        await _service.StartInvestigationAsync(created.Value!.Id);
        await _service.BeginAnalysisAsync(created.Value.Id);

        // Act
        var result = await _service.ReopenInvestigationAsync(created.Value.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotResolved", result.Error.Code);
    }

    [Fact]
    public async Task ReopenInvestigation_NotFound_Fails()
    {
        // Act
        var result = await _service.ReopenInvestigationAsync(Guid.NewGuid());

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task GetInvestigationById_Existing_ReturnsDto()
    {
        // Arrange
        var created = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Test Investigation", null));

        // Act
        var result = await _service.GetInvestigationByIdAsync(created.Value!.Id);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal("Test Investigation", result.Value!.Title);
        Assert.Equal("New", result.Value.Status);
    }

    [Fact]
    public async Task GetInvestigationById_NotFound_Fails()
    {
        // Act
        var result = await _service.GetInvestigationByIdAsync(Guid.NewGuid());

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Investigation.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task GetInvestigationsPaged_ReturnsPageWithCorrectOrdering()
    {
        // Arrange - create 3 investigations with staggered timestamps
        await _service.CreateInvestigationAsync(new CreateInvestigationRequest("First", null));
        await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Second", null));
        await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Third", null));

        // Act
        var paged = (await _service.GetInvestigationsPagedAsync(null, 1, 10)).Value!;

        // Assert - CreatedAt descending, most recent first
        Assert.Equal(3, paged.TotalCount);
        Assert.Equal(3, paged.Items.Count);
        Assert.Equal("Third", paged.Items[0].Title);
        Assert.Equal("Second", paged.Items[1].Title);
        Assert.Equal("First", paged.Items[2].Title);
    }

    [Fact]
    public async Task GetInvestigationsPaged_WithStatusFilter_ReturnsMatchingItems()
    {
        // Arrange
        var created1 = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Investigation 1", null));
        var created2 = await _service.CreateInvestigationAsync(new CreateInvestigationRequest("Investigation 2", null));
        await _service.StartInvestigationAsync(created1.Value!.Id);
        await _service.StartInvestigationAsync(created2.Value!.Id);
        await _service.BeginAnalysisAsync(created1.Value.Id);

        // Act - filter by Collecting status
        var paged = (await _service.GetInvestigationsPagedAsync("Collecting", 1, 10)).Value!;

        // Assert
        Assert.Equal(1, paged.TotalCount);
        Assert.Single(paged.Items);
        Assert.Equal("Investigation 2", paged.Items[0].Title);
    }

    private sealed class TestTimeProvider : TimeProvider
    {
        private static int _counter;
        private readonly DateTimeOffset _baseTime;
        public TestTimeProvider(DateTimeOffset baseTime) => _baseTime = baseTime;
        public override DateTimeOffset GetUtcNow() => _baseTime.AddSeconds(Interlocked.Increment(ref _counter));
    }
}
