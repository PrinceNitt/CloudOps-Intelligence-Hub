using CloudOps.Application.Common;
using CloudOps.Application.Dtos;
using CloudOps.Application.Interfaces;
using CloudOps.Domain.Common;
using CloudOps.Domain.Evidence;
using CloudOps.Domain.Interfaces;
using CloudOps.Domain.Investigations;
using Microsoft.Extensions.Logging;

namespace CloudOps.Application.Services;

public class EvidenceService : IEvidenceService
{
    private readonly IEvidenceRepository _evidenceRepository;
    private readonly IInvestigationRepository _investigationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<EvidenceService> _logger;

    public EvidenceService(
        IEvidenceRepository evidenceRepository,
        IInvestigationRepository investigationRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ILogger<EvidenceService> logger)
    {
        _evidenceRepository = evidenceRepository;
        _investigationRepository = investigationRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<EvidenceDto>> CollectEvidenceAsync(
        Guid investigationId,
        CollectEvidenceRequest request,
        CancellationToken cancellationToken = default)
    {
        if (investigationId == Guid.Empty)
        {
            return FailCollect("Validation.Error", "InvestigationId cannot be empty.");
        }

        if (!EvidenceSource.TryParse(request.Source, out var source))
        {
            return FailCollect(
                "Evidence.SourceInvalid",
                "Source must be Logs, Metrics, Traces, Deployment, Alert, or Manual.");
        }

        var exists = await _investigationRepository.ExistsAsync(investigationId, cancellationToken);
        if (!exists)
        {
            return FailCollect("Investigation.NotFound", $"Investigation {investigationId} was not found.");
        }

        var id = EvidenceId.CreateNew();
        var collectResult = EvidenceItem.Collect(
            id,
            InvestigationId.FromGuid(investigationId),
            source!,
            request.Title,
            request.Summary,
            _timeProvider);

        if (collectResult.IsFailure)
        {
            return FailCollect(collectResult.Error.Code, collectResult.Error.Message);
        }

        var item = collectResult.Value;
        await _evidenceRepository.AddAsync(item, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Collected evidence {EvidenceId} for investigation {InvestigationId} from source {Source}",
            item.Id.Value,
            investigationId,
            item.Source.Value);

        return Result<EvidenceDto>.Success(ToDto(item));
    }

    public async Task<Result<IReadOnlyList<EvidenceDto>>> GetByInvestigationIdAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default)
    {
        if (investigationId == Guid.Empty)
        {
            return Result<IReadOnlyList<EvidenceDto>>.Failure(
                Error.Failure("Validation.Error", "InvestigationId cannot be empty."));
        }

        var exists = await _investigationRepository.ExistsAsync(investigationId, cancellationToken);
        if (!exists)
        {
            _logger.LogWarning("Investigation {InvestigationId} was not found while listing evidence", investigationId);
            return Result<IReadOnlyList<EvidenceDto>>.Failure(
                Error.Failure("Investigation.NotFound", $"Investigation {investigationId} was not found."));
        }

        var items = await _evidenceRepository.GetByInvestigationIdAsync(
            InvestigationId.FromGuid(investigationId),
            cancellationToken);

        _logger.LogInformation(
            "Listed {Count} evidence items for investigation {InvestigationId}",
            items.Count,
            investigationId);

        return Result<IReadOnlyList<EvidenceDto>>.Success(items.Select(ToDto).ToList().AsReadOnly());
    }

    private Result<EvidenceDto> FailCollect(string code, string message)
    {
        _logger.LogWarning("Evidence collection rejected with {ErrorCode}", code);
        return Result<EvidenceDto>.Failure(Error.Failure(code, message));
    }

    private static EvidenceDto ToDto(EvidenceItem item) => new(
        item.Id.Value,
        item.InvestigationId.Value,
        item.Source.Value,
        item.Title,
        item.Summary,
        item.CollectedAt);
}
