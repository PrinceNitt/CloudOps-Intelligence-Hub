using CloudOps.Application.Dtos;
using CloudOps.Application.Services;
using CloudOps.Domain.Investigations;
using CloudOps.Infrastructure.Persistence;
using CloudOps.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CloudOps.Tests.Application.Services;

public class EvidenceAndRcaServiceTests : IDisposable
{
    private readonly CloudOpsDbContext _context;
    private readonly EvidenceService _evidenceService;
    private readonly RcaService _rcaService;
    private readonly TestTimeProvider _timeProvider;

    public EvidenceAndRcaServiceTests()
    {
        var options = new DbContextOptionsBuilder<CloudOpsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new CloudOpsDbContext(options);
        _context.Database.EnsureCreated();

        _timeProvider = new TestTimeProvider(new DateTimeOffset(2026, 12, 24, 0, 0, 0, TimeSpan.Zero));
        var investigationRepo = new InvestigationRepository(_context);
        var evidenceRepo = new EvidenceRepository(_context);
        var rcaRepo = new RcaReportRepository(_context);
        var unitOfWork = new UnitOfWork(_context);

        _evidenceService = new EvidenceService(
            evidenceRepo,
            investigationRepo,
            unitOfWork,
            _timeProvider,
            NullLogger<EvidenceService>.Instance);

        _rcaService = new RcaService(
            rcaRepo,
            investigationRepo,
            evidenceRepo,
            new HeuristicRcaAnalyzer(),
            unitOfWork,
            _timeProvider,
            NullLogger<RcaService>.Instance);
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task CollectEvidence_ValidRequest_PersistsAndListsEvidence()
    {
        var investigationId = await SeedInvestigationAsync("Latency spike on checkout");

        var collected = await _evidenceService.CollectEvidenceAsync(
            investigationId,
            new CollectEvidenceRequest("Logs", "502 burst in ingress", "Upstream timeout after deploy v2.4"));

        Assert.True(collected.IsSuccess);
        Assert.Equal("Logs", collected.Value!.Source);

        var listed = await _evidenceService.GetByInvestigationIdAsync(investigationId);
        Assert.True(listed.IsSuccess);
        Assert.Single(listed.Value!);
        Assert.Equal(collected.Value.Id, listed.Value![0].Id);
    }

    [Fact]
    public async Task CollectEvidence_UnknownInvestigation_ReturnsNotFound()
    {
        var result = await _evidenceService.CollectEvidenceAsync(
            Guid.NewGuid(),
            new CollectEvidenceRequest("Metrics", "CPU 99%", "Sustained saturation"));

        Assert.True(result.IsFailure);
        Assert.Equal("Investigation.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task CollectEvidence_InvalidSource_ReturnsFailure()
    {
        var investigationId = await SeedInvestigationAsync("DB lock contention");

        var result = await _evidenceService.CollectEvidenceAsync(
            investigationId,
            new CollectEvidenceRequest("UnknownSource", "Title", "Summary"));

        Assert.True(result.IsFailure);
        Assert.Equal("Evidence.SourceInvalid", result.Error.Code);
    }

    [Fact]
    public async Task GenerateRca_WithNoEvidence_ReturnsNoEvidenceFailure()
    {
        var investigationId = await SeedInvestigationAsync("Empty investigation");

        var result = await _rcaService.GenerateRcaAsync(investigationId);

        Assert.True(result.IsFailure);
        Assert.Equal("Rca.NoEvidence", result.Error.Code);
    }

    [Fact]
    public async Task GenerateRca_WithCollectedEvidence_GeneratesAndApprovesReport()
    {
        var investigationId = await SeedInvestigationAsync("Payment gateway 503s");

        await _evidenceService.CollectEvidenceAsync(
            investigationId,
            new CollectEvidenceRequest("Deployment", "Deploy v4.12", "Rolled out new connection pool settings"));
        await _evidenceService.CollectEvidenceAsync(
            investigationId,
            new CollectEvidenceRequest("Logs", "Pool exhausted", "SqlException timeout waiting for pool"));
        await _evidenceService.CollectEvidenceAsync(
            investigationId,
            new CollectEvidenceRequest("Metrics", "Active connections maxed", "100% pool utilization"));

        var generated = await _rcaService.GenerateRcaAsync(investigationId);

        Assert.True(generated.IsSuccess);
        Assert.Equal("High", generated.Value!.Confidence);
        Assert.False(generated.Value.IsApproved);

        var approve = await _rcaService.ApproveRcaAsync(generated.Value.Id);
        Assert.True(approve.IsSuccess);

        var approveAgain = await _rcaService.ApproveRcaAsync(generated.Value.Id);
        Assert.True(approveAgain.IsFailure);
        Assert.Equal("Rca.AlreadyApproved", approveAgain.Error.Code);

        var listed = await _rcaService.GetByInvestigationIdAsync(investigationId);
        Assert.True(listed.IsSuccess);
        Assert.Single(listed.Value!);
        Assert.True(listed.Value![0].IsApproved);
        Assert.NotNull(listed.Value[0].ApprovedAt);
    }

    private async Task<Guid> SeedInvestigationAsync(string title)
    {
        var investigation = Investigation.Create(
            InvestigationId.CreateNew(),
            null,
            title,
            _timeProvider).Value!;
        _context.Investigations.Add(investigation);
        await _context.SaveChangesAsync();
        return investigation.Id.Value;
    }

    private sealed class TestTimeProvider : TimeProvider
    {
        private int _tick;
        private readonly DateTimeOffset _start;
        public TestTimeProvider(DateTimeOffset start) => _start = start;
        public override DateTimeOffset GetUtcNow() => _start.AddSeconds(Interlocked.Increment(ref _tick));
    }
}
