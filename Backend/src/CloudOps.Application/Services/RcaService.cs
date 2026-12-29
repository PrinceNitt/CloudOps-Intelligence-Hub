using CloudOps.Application.Common;
using CloudOps.Application.Dtos;
using CloudOps.Application.Interfaces;
using CloudOps.Domain.Common;
using CloudOps.Domain.Interfaces;
using CloudOps.Domain.Investigations;
using CloudOps.Domain.Rca;
using Microsoft.Extensions.Logging;

namespace CloudOps.Application.Services;

public class RcaService : IRcaService
{
    private readonly IRcaReportRepository _rcaReportRepository;
    private readonly IInvestigationRepository _investigationRepository;
    private readonly IEvidenceRepository _evidenceRepository;
    private readonly IRcaAnalyzer _analyzer;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RcaService> _logger;

    public RcaService(
        IRcaReportRepository rcaReportRepository,
        IInvestigationRepository investigationRepository,
        IEvidenceRepository evidenceRepository,
        IRcaAnalyzer analyzer,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ILogger<RcaService> logger)
    {
        _rcaReportRepository = rcaReportRepository;
        _investigationRepository = investigationRepository;
        _evidenceRepository = evidenceRepository;
        _analyzer = analyzer;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<RcaReportDto>> GenerateRcaAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default)
    {
        if (investigationId == Guid.Empty)
        {
            return FailGenerate("Validation.Error", "InvestigationId cannot be empty.");
        }

        var investigation = await _investigationRepository.GetByIdAsync(investigationId, cancellationToken);
        if (investigation is null)
        {
            return FailGenerate("Investigation.NotFound", $"Investigation {investigationId} was not found.");
        }

        var evidence = await _evidenceRepository.GetByInvestigationIdAsync(
            InvestigationId.FromGuid(investigationId),
            cancellationToken);

        if (evidence.Count == 0)
        {
            return FailGenerate(
                "Rca.NoEvidence",
                $"Investigation {investigationId} has no collected evidence to analyze.");
        }

        var analysis = await _analyzer.AnalyzeAsync(investigation, evidence, cancellationToken);
        if (!RcaConfidence.TryParse(analysis.Confidence, out var confidence))
        {
            confidence = RcaConfidence.Low;
        }

        var id = RcaReportId.CreateNew();
        var generateResult = RcaReport.Generate(
            id,
            InvestigationId.FromGuid(investigationId),
            analysis.RootCause,
            analysis.Summary,
            confidence!,
            analysis.RecommendedActions,
            _timeProvider);

        if (generateResult.IsFailure)
        {
            return FailGenerate(generateResult.Error.Code, generateResult.Error.Message);
        }

        var report = generateResult.Value;
        await _rcaReportRepository.AddAsync(report, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Generated RCA report {RcaReportId} for investigation {InvestigationId} with confidence {Confidence}",
            report.Id.Value,
            investigationId,
            report.Confidence.Value);

        return Result<RcaReportDto>.Success(ToDto(report));
    }

    public async Task<Result<IReadOnlyList<RcaReportDto>>> GetByInvestigationIdAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default)
    {
        if (investigationId == Guid.Empty)
        {
            return Result<IReadOnlyList<RcaReportDto>>.Failure(
                Error.Failure("Validation.Error", "InvestigationId cannot be empty."));
        }

        var exists = await _investigationRepository.ExistsAsync(investigationId, cancellationToken);
        if (!exists)
        {
            return Result<IReadOnlyList<RcaReportDto>>.Failure(
                Error.Failure("Investigation.NotFound", $"Investigation {investigationId} was not found."));
        }

        var reports = await _rcaReportRepository.GetByInvestigationIdAsync(
            InvestigationId.FromGuid(investigationId),
            cancellationToken);

        _logger.LogInformation(
            "Listed {Count} RCA reports for investigation {InvestigationId}",
            reports.Count,
            investigationId);

        return Result<IReadOnlyList<RcaReportDto>>.Success(reports.Select(ToDto).ToList().AsReadOnly());
    }

    public async Task<Result> ApproveRcaAsync(
        Guid rcaReportId,
        CancellationToken cancellationToken = default)
    {
        var report = await _rcaReportRepository.GetByIdAsync(rcaReportId, cancellationToken);
        if (report is null)
        {
            _logger.LogWarning("RCA report {RcaReportId} was not found", rcaReportId);
            return Result.Failure(Error.Failure("Rca.NotFound", $"RCA report {rcaReportId} was not found."));
        }

        var result = report.Approve(_timeProvider);
        if (result.IsFailure)
        {
            _logger.LogWarning("RCA report {RcaReportId} approval rejected with {ErrorCode}", rcaReportId, result.Error.Code);
            return result;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Approved RCA report {RcaReportId}", rcaReportId);
        return Result.Success();
    }

    private Result<RcaReportDto> FailGenerate(string code, string message)
    {
        _logger.LogWarning("RCA generation rejected with {ErrorCode}", code);
        return Result<RcaReportDto>.Failure(Error.Failure(code, message));
    }

    private static RcaReportDto ToDto(RcaReport report) => new(
        report.Id.Value,
        report.InvestigationId.Value,
        report.RootCause,
        report.Summary,
        report.Confidence.Value,
        report.RecommendedActions,
        report.GeneratedAt,
        report.IsApproved,
        report.ApprovedAt);
}
