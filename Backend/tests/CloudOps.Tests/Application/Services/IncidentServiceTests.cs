using CloudOps.Application.Dtos;
using Microsoft.Extensions.Logging.Abstractions;
using CloudOps.Application.Interfaces;
using CloudOps.Application.Services;
using CloudOps.Domain.Incidents;
using CloudOps.Domain.Investigations;
using CloudOps.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CloudOps.Tests.Application.Services;

public class IncidentServiceTests : IDisposable
{
    private readonly CloudOpsDbContext _context;
    private readonly IIncidentService _service;

    public IncidentServiceTests()
    {
        var options = new DbContextOptionsBuilder<CloudOpsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new CloudOpsDbContext(options);
        _context.Database.EnsureCreated();

        var timeProvider = new TestTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var incidentRepository = new CloudOps.Infrastructure.Persistence.Repositories.IncidentRepository(_context);
        var unitOfWork = new CloudOps.Infrastructure.Persistence.UnitOfWork(_context);
        _service = new IncidentService(incidentRepository, unitOfWork, timeProvider, NullLogger<IncidentService>.Instance);
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task ReportIncident_ValidRequest_CreatesOpenIncident()
    {
        // Arrange
        var request = new ReportIncidentRequest("Test Incident", "High");

        // Act
        var result = await _service.ReportIncidentAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("Test Incident", result.Value.Title);
        Assert.Equal("Open", result.Value.Status);
        Assert.Equal("High", result.Value.Severity);
        Assert.Null(result.Value.ResolvedAt);
    }

    [Fact]
    public async Task ReportIncident_EmptyTitle_Fails()
    {
        // Arrange
        var request = new ReportIncidentRequest(string.Empty, "High");

        // Act
        var result = await _service.ReportIncidentAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.TitleRequired", result.Error.Code);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task ReportIncident_EmptySeverity_Fails()
    {
        // Arrange
        var request = new ReportIncidentRequest("Test Incident", string.Empty);

        // Act
        var result = await _service.ReportIncidentAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.SeverityRequired", result.Error.Code);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task ReportIncident_InvalidSeverity_Fails()
    {
        var request = new ReportIncidentRequest("Test Incident", "Foo");

        var result = await _service.ReportIncidentAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.SeverityInvalid", result.Error.Code);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task ReportIncident_TitleTooLong_Fails()
    {
        var request = new ReportIncidentRequest(new string('a', Incident.MaxTitleLength + 1), "High");

        var result = await _service.ReportIncidentAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.TitleTooLong", result.Error.Code);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task MitigateIncident_OpenIncident_TransitionsToMitigated()
    {
        // Arrange
        var reported = await _service.ReportIncidentAsync(new ReportIncidentRequest("Test Incident", "High"));

        // Act
        var result = await _service.MitigateIncidentAsync(reported.Value!.Id);

        // Assert
        Assert.True(result.IsSuccess);
        var dto = await _service.GetIncidentByIdAsync(reported.Value.Id);
        Assert.Equal("Mitigated", dto.Value!.Status);
    }

    [Fact]
    public async Task MitigateIncident_AlreadyMitigated_Fails()
    {
        // Arrange
        var reported = await _service.ReportIncidentAsync(new ReportIncidentRequest("Test Incident", "High"));
        await _service.MitigateIncidentAsync(reported.Value!.Id);

        // Act
        var result = await _service.MitigateIncidentAsync(reported.Value.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.AlreadyMitigated", result.Error.Code);
    }

    [Fact]
    public async Task MitigateIncident_NotFound_Fails()
    {
        // Act
        var result = await _service.MitigateIncidentAsync(Guid.NewGuid());

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task ResolveIncident_MitigatedIncident_TransitionsToResolved()
    {
        // Arrange
        var reported = await _service.ReportIncidentAsync(new ReportIncidentRequest("Test Incident", "High"));
        await _service.MitigateIncidentAsync(reported.Value!.Id);

        // Act
        var result = await _service.ResolveIncidentAsync(reported.Value.Id);

        // Assert
        Assert.True(result.IsSuccess);
        var dto = await _service.GetIncidentByIdAsync(reported.Value.Id);
        Assert.Equal("Resolved", dto.Value!.Status);
        Assert.NotNull(dto.Value.ResolvedAt);
    }

    [Fact]
    public async Task ResolveIncident_NotMitigated_Fails()
    {
        // Arrange
        var reported = await _service.ReportIncidentAsync(new ReportIncidentRequest("Test Incident", "High"));

        // Act
        var result = await _service.ResolveIncidentAsync(reported.Value!.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.NotMitigated", result.Error.Code);
    }

    [Fact]
    public async Task ReopenIncident_ResolvedIncident_TransitionsToOpen()
    {
        // Arrange
        var reported = await _service.ReportIncidentAsync(new ReportIncidentRequest("Test Incident", "High"));
        await _service.MitigateIncidentAsync(reported.Value!.Id);
        await _service.ResolveIncidentAsync(reported.Value.Id);

        // Act
        var result = await _service.ReopenIncidentAsync(reported.Value.Id);

        // Assert
        Assert.True(result.IsSuccess);
        var dto = await _service.GetIncidentByIdAsync(reported.Value.Id);
        Assert.Equal("Open", dto.Value!.Status);
        Assert.Null(dto.Value.ResolvedAt);
    }

    [Fact]
    public async Task ReopenIncident_NotResolved_Fails()
    {
        // Arrange
        var reported = await _service.ReportIncidentAsync(new ReportIncidentRequest("Test Incident", "High"));

        // Act
        var result = await _service.ReopenIncidentAsync(reported.Value!.Id);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.NotResolved", result.Error.Code);
    }

    [Fact]
    public async Task GetIncidentById_Existing_ReturnsDto()
    {
        // Arrange
        var reported = await _service.ReportIncidentAsync(new ReportIncidentRequest("Test Incident", "High"));

        // Act
        var result = await _service.GetIncidentByIdAsync(reported.Value!.Id);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal("Test Incident", result.Value!.Title);
        Assert.Equal("Open", result.Value.Status);
    }

    [Fact]
    public async Task GetIncidentById_NotFound_Fails()
    {
        // Act
        var result = await _service.GetIncidentByIdAsync(Guid.NewGuid());

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Incident.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task GetIncidentsPaged_ReturnsPageWithCorrectOrdering()
    {
        // Arrange - create 3 incidents with staggered timestamps via separate time providers
        await _service.ReportIncidentAsync(new ReportIncidentRequest("First", "High"));
        await _service.ReportIncidentAsync(new ReportIncidentRequest("Second", "Medium"));
        await _service.ReportIncidentAsync(new ReportIncidentRequest("Third", "Low"));

        // Act
        var paged = (await _service.GetIncidentsPagedAsync(null, 1, 10)).Value!;

        // Assert - CreatedAt descending, most recent first
        Assert.Equal(3, paged.TotalCount);
        Assert.Equal(3, paged.Items.Count);
        Assert.Equal("Third", paged.Items[0].Title);
        Assert.Equal("Second", paged.Items[1].Title);
        Assert.Equal("First", paged.Items[2].Title);
    }

    [Fact]
    public async Task GetIncidentsPaged_WithStatusFilter_ReturnsMatchingItems()
    {
        // Arrange - one open, one mitigated, one open
        var open1 = await _service.ReportIncidentAsync(new ReportIncidentRequest("Open Incident 1", "High"));
        var mitigated = await _service.ReportIncidentAsync(new ReportIncidentRequest("Mitigated Incident", "High"));
        await _service.MitigateIncidentAsync(mitigated.Value!.Id);
        var open2 = await _service.ReportIncidentAsync(new ReportIncidentRequest("Open Incident 2", "Medium"));

        // Act - filter by Mitigated status
        var paged = (await _service.GetIncidentsPagedAsync("Mitigated", 1, 10)).Value!;

        // Assert
        Assert.Equal(1, paged.TotalCount);
        Assert.Single(paged.Items);
        Assert.Equal("Mitigated Incident", paged.Items[0].Title);
        Assert.Equal("Mitigated", paged.Items[0].Status);
    }

    [Fact]
    public async Task GetIncidentsPaged_WithStatusFilter_ReturnsEmptyWhenNoMatch()
    {
        // Arrange - one open incident only
        await _service.ReportIncidentAsync(new ReportIncidentRequest("Open Incident", "High"));

        // Act - filter by Resolved status (none exist)
        var paged = (await _service.GetIncidentsPagedAsync("Resolved", 1, 10)).Value!;

        // Assert
        Assert.Equal(0, paged.TotalCount);
        Assert.Empty(paged.Items);
    }

    private sealed class TestTimeProvider : TimeProvider
    {
        private static int _counter;
        private readonly DateTimeOffset _baseTime;
        public TestTimeProvider(DateTimeOffset baseTime) => _baseTime = baseTime;
        public override DateTimeOffset GetUtcNow() => _baseTime.AddSeconds(Interlocked.Increment(ref _counter));
    }
}
