using CloudOps.Application.Common;
using CloudOps.Application.Dtos;
using CloudOps.Application.Interfaces;
using CloudOps.Domain.Common;
using CloudOps.Domain.Incidents;
using CloudOps.Domain.Investigations;
using CloudOps.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace CloudOps.Application.Services;

/// <summary>
/// Application service implementing Investigation use cases.
/// Orchestrates the Investigation aggregate and persists changes via IUnitOfWork.
/// </summary>
public class InvestigationService : IInvestigationService
{
    private readonly IInvestigationRepository _investigationRepository;
    private readonly IIncidentRepository _incidentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<InvestigationService> _logger;

    public InvestigationService(
        IInvestigationRepository investigationRepository,
        IIncidentRepository incidentRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ILogger<InvestigationService> logger)
    {
        _investigationRepository = investigationRepository;
        _incidentRepository = incidentRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<InvestigationDto>> CreateInvestigationAsync(
        CreateInvestigationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return FailCreate("Investigation.TitleRequired", "Title is required.");
        }

        if (request.Title.Length > Investigation.MaxTitleLength)
        {
            return FailCreate("Investigation.TitleTooLong", $"Title must be {Investigation.MaxTitleLength} characters or fewer.");
        }

        IncidentId? relatedIncidentId = null;
        if (request.RelatedIncidentId is not null)
        {
            if (request.RelatedIncidentId.Value == Guid.Empty)
            {
                return FailCreate("Validation.Error", "RelatedIncidentId cannot be empty.");
            }

            var exists = await _incidentRepository.ExistsAsync(request.RelatedIncidentId.Value, cancellationToken);
            if (!exists)
            {
                return FailCreate(
                    "Investigation.RelatedIncidentNotFound",
                    $"Incident {request.RelatedIncidentId.Value} was not found.");
            }

            relatedIncidentId = IncidentId.FromGuid(request.RelatedIncidentId.Value);
        }

        var id = InvestigationId.CreateNew();
        var createResult = Investigation.Create(id, relatedIncidentId, request.Title, _timeProvider);
        if (createResult.IsFailure)
        {
            return FailCreate(createResult.Error.Code, createResult.Error.Message);
        }

        var investigation = createResult.Value;
        await _investigationRepository.AddAsync(investigation, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Created investigation {InvestigationId} related to incident {RelatedIncidentId}",
            investigation.Id.Value,
            investigation.RelatedIncidentId?.Value);

        return Result<InvestigationDto>.Success(ToDto(investigation));
    }

    public async Task<Result> StartInvestigationAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default)
    {
        var investigation = await _investigationRepository.GetByIdAsync(investigationId, cancellationToken);
        if (investigation is null)
        {
            return FailTransition(investigationId, "Start", "Investigation.NotFound", $"Investigation {investigationId} was not found.");
        }

        var result = investigation.StartInvestigation(_timeProvider);
        if (result.IsFailure)
        {
            return FailTransition(investigationId, "Start", result.Error.Code, result.Error.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Started investigation {InvestigationId}", investigationId);
        return Result.Success();
    }

    public async Task<Result> BeginAnalysisAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default)
    {
        var investigation = await _investigationRepository.GetByIdAsync(investigationId, cancellationToken);
        if (investigation is null)
        {
            return FailTransition(investigationId, "Analyze", "Investigation.NotFound", $"Investigation {investigationId} was not found.");
        }

        var result = investigation.BeginAnalysis(_timeProvider);
        if (result.IsFailure)
        {
            return FailTransition(investigationId, "Analyze", result.Error.Code, result.Error.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Started analysis for investigation {InvestigationId}", investigationId);
        return Result.Success();
    }

    public async Task<Result> ResolveInvestigationAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default)
    {
        var investigation = await _investigationRepository.GetByIdAsync(investigationId, cancellationToken);
        if (investigation is null)
        {
            return FailTransition(investigationId, "Resolve", "Investigation.NotFound", $"Investigation {investigationId} was not found.");
        }

        var result = investigation.ResolveInvestigation(_timeProvider);
        if (result.IsFailure)
        {
            return FailTransition(investigationId, "Resolve", result.Error.Code, result.Error.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Resolved investigation {InvestigationId}", investigationId);
        return Result.Success();
    }

    public async Task<Result> ReopenInvestigationAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default)
    {
        var investigation = await _investigationRepository.GetByIdAsync(investigationId, cancellationToken);
        if (investigation is null)
        {
            return FailTransition(investigationId, "Reopen", "Investigation.NotFound", $"Investigation {investigationId} was not found.");
        }

        var result = investigation.ReopenInvestigation(_timeProvider);
        if (result.IsFailure)
        {
            return FailTransition(investigationId, "Reopen", result.Error.Code, result.Error.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Reopened investigation {InvestigationId}", investigationId);
        return Result.Success();
    }

    public async Task<Result<InvestigationDto>> GetInvestigationByIdAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default)
    {
        var investigation = await _investigationRepository.GetByIdAsync(investigationId, cancellationToken);
        if (investigation is null)
        {
            _logger.LogWarning("Investigation {InvestigationId} was not found", investigationId);
            return Result<InvestigationDto>.Failure(Error.Failure("Investigation.NotFound", $"Investigation {investigationId} was not found."));
        }

        _logger.LogInformation("Retrieved investigation {InvestigationId}", investigationId);
        return Result<InvestigationDto>.Success(ToDto(investigation));
    }

    public async Task<Result<PagedResult<InvestigationDto>>> GetInvestigationsPagedAsync(
        string? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1)
        {
            return FailList("pageNumber must be greater than or equal to 1.");
        }

        if (pageSize < 1)
        {
            return FailList("pageSize must be greater than or equal to 1.");
        }

        if (pageSize > 100)
        {
            return FailList("pageSize must be less than or equal to 100.");
        }

        InvestigationStatus? filter = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!InvestigationStatus.TryParse(status, out var parsedStatus))
            {
                return FailList("status must be New, Collecting, Analyzing, or Resolved.");
            }

            filter = parsedStatus;
        }

        var paged = await _investigationRepository.GetPagedAsync(filter, pageNumber, pageSize, cancellationToken);
        _logger.LogInformation(
            "Listed investigations page {PageNumber} size {PageSize} total {TotalCount}",
            pageNumber,
            pageSize,
            paged.TotalCount);
        return Result<PagedResult<InvestigationDto>>.Success(new PagedResult<InvestigationDto>(
            paged.Items.Select(ToDto).ToList().AsReadOnly(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount));
    }

    private Result<InvestigationDto> FailCreate(string code, string message)
    {
        _logger.LogWarning("Investigation create rejected with {ErrorCode}", code);
        return Result<InvestigationDto>.Failure(Error.Failure(code, message));
    }

    private Result FailTransition(Guid investigationId, string action, string code, string message)
    {
        _logger.LogWarning(
            "Investigation {InvestigationId} {Action} rejected with {ErrorCode}",
            investigationId,
            action,
            code);
        return Result.Failure(Error.Failure(code, message));
    }

    private Result<PagedResult<InvestigationDto>> FailList(string message)
    {
        _logger.LogWarning("Investigation list rejected with {ErrorCode}", "Validation.Error");
        return Result<PagedResult<InvestigationDto>>.Failure(Error.Failure("Validation.Error", message));
    }

    private static InvestigationDto ToDto(Investigation investigation) => new(
        investigation.Id.Value,
        investigation.RelatedIncidentId?.Value,
        investigation.Title,
        investigation.Status.Value,
        investigation.CreatedAt,
        investigation.UpdatedAt,
        investigation.ResolvedAt);
}
