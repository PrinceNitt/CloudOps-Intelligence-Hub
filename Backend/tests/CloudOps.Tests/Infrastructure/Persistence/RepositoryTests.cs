using CloudOps.Domain.Incidents;
using CloudOps.Domain.Investigations;
using CloudOps.Infrastructure.Persistence;
using CloudOps.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CloudOps.Tests.Infrastructure.Persistence;

public class RepositoryTests : IDisposable
{
    private readonly CloudOpsDbContext _context;

    public RepositoryTests()
    {
        var options = new DbContextOptionsBuilder<CloudOpsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new CloudOpsDbContext(options);
        _context.Database.EnsureCreated();
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task GenericRepository_AddAsync_GetByIdAsync_RoundTrip()
    {
        // Arrange
        var repository = new Repository<Incident>(_context);
        var id = IncidentId.FromGuid(Guid.NewGuid());
        var incident = Incident.Report(id, "Test Incident", Severity.High,
            new TestTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))).Value;

        // Act
        await repository.AddAsync(incident);
        await _context.SaveChangesAsync();

        var loaded = await repository.GetByIdAsync(id.Value);

        // Assert
        Assert.NotNull(loaded);
        Assert.Equal(id.Value, loaded!.Id.Value);
        Assert.Equal("Test Incident", loaded.Title);
    }

    [Fact]
    public async Task GenericRepository_ExistsAsync_ReturnsTrueAfterAdd()
    {
        // Arrange
        var repository = new Repository<Incident>(_context);
        var id = IncidentId.FromGuid(Guid.NewGuid());
        var incident = Incident.Report(id, "Test Incident", Severity.High,
            new TestTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))).Value;

        // Act
        await repository.AddAsync(incident);
        await _context.SaveChangesAsync();

        // Assert
        Assert.True(await repository.ExistsAsync(id.Value));
        Assert.False(await repository.ExistsAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task IncidentRepository_GetByStatusAsync_FiltersByStatus()
    {
        // Arrange
        var repository = new IncidentRepository(_context);
        var openId = IncidentId.FromGuid(Guid.NewGuid());
        var resolvedId = IncidentId.FromGuid(Guid.NewGuid());

        var openIncident = Incident.Report(openId, "Open Incident", Severity.High,
            new TestTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))).Value;

        var resolvedIncident = Incident.Report(resolvedId, "Resolved Incident", Severity.High,
            new TestTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))).Value;
        resolvedIncident.MitigateIncident(
            new TestTimeProvider(new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero)));
        resolvedIncident.ResolveIncident(
            new TestTimeProvider(new DateTimeOffset(2026, 1, 3, 0, 0, 0, TimeSpan.Zero)));

        _context.Incidents.Add(openIncident);
        _context.Incidents.Add(resolvedIncident);
        await _context.SaveChangesAsync();

        // Act
        var openIncidents = await repository.GetByStatusAsync(IncidentStatus.Open);
        var resolvedIncidents = await repository.GetByStatusAsync(IncidentStatus.Resolved);

        // Assert
        Assert.Single(openIncidents);
        Assert.Equal(openId.Value, openIncidents[0].Id.Value);
        Assert.Single(resolvedIncidents);
        Assert.Equal(resolvedId.Value, resolvedIncidents[0].Id.Value);
    }

    [Fact]
    public async Task InvestigationRepository_GetByRelatedIncidentIdAsync_FiltersByIncident()
    {
        // Arrange
        var repository = new InvestigationRepository(_context);
        var incidentId = IncidentId.FromGuid(Guid.NewGuid());
        var otherIncidentId = IncidentId.FromGuid(Guid.NewGuid());

        var investigation1 = Investigation.Create(
            InvestigationId.FromGuid(Guid.NewGuid()), incidentId, "Investigation 1",
            new TestTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))).Value;
        var investigation2 = Investigation.Create(
            InvestigationId.FromGuid(Guid.NewGuid()), incidentId, "Investigation 2",
            new TestTimeProvider(new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero))).Value;
        var investigation3 = Investigation.Create(
            InvestigationId.FromGuid(Guid.NewGuid()), otherIncidentId, "Investigation 3",
            new TestTimeProvider(new DateTimeOffset(2026, 1, 3, 0, 0, 0, TimeSpan.Zero))).Value;

        _context.Investigations.Add(investigation1);
        _context.Investigations.Add(investigation2);
        _context.Investigations.Add(investigation3);
        await _context.SaveChangesAsync();

        // Act
        var linked = await repository.GetByRelatedIncidentIdAsync(incidentId);
        var other = await repository.GetByRelatedIncidentIdAsync(otherIncidentId);

        // Assert
        Assert.Equal(2, linked.Count);
        Assert.Single(other);
    }

    [Fact]
    public async Task InvestigationRepository_GetByStatusAsync_FiltersByStatus()
    {
        // Arrange
        var repository = new InvestigationRepository(_context);
        var timeProvider = new TestTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

        var newInvestigation = Investigation.Create(
            InvestigationId.FromGuid(Guid.NewGuid()), null, "New Investigation",
            timeProvider).Value;
        newInvestigation.StartInvestigation(timeProvider);
        newInvestigation.BeginAnalysis(timeProvider);

        var resolvingTimeProvider = new TestTimeProvider(new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero));
        newInvestigation.ResolveInvestigation(resolvingTimeProvider);

        _context.Investigations.Add(newInvestigation);
        await _context.SaveChangesAsync();

        // Act
        var resolvedInvestigations = await repository.GetByStatusAsync(InvestigationStatus.Resolved);
        var newInvestigations = await repository.GetByStatusAsync(InvestigationStatus.New);

        // Assert
        Assert.Single(resolvedInvestigations);
        Assert.Empty(newInvestigations);
    }

    private sealed class TestTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public TestTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
    }
}
