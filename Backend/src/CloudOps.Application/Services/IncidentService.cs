using CloudOps.Application.Common;
using CloudOps.Application.Dtos;
using CloudOps.Application.Interfaces;
using CloudOps.Domain.Common;
using CloudOps.Domain.Incidents;
using CloudOps.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace CloudOps.Application.Services;

/// <summary>
/// Application service implementing Incident use cases.
/// Orchestrates the Incident aggregate and persists changes via IUnitOfWork.
/// </summary>
public class IncidentService : IIncidentService
{
    private readonly IIncidentRepository _incidentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<IncidentService> _logger;

    public IncidentService(
        IIncidentRepository incidentRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ILogger<IncidentService> logger)
    {
        _incidentRepository = incidentRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<IncidentDto>> ReportIncidentAsync(
        ReportIncidentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return FailReport("Incident.TitleRequired", "Title is required.");
        }

        if (request.Title.Length > Incident.MaxTitleLength)
        {
            return FailReport("Incident.TitleTooLong", $"Title must be {Incident.MaxTitleLength} characters or fewer.");
        }

        if (string.IsNullOrWhiteSpace(request.Severity))
        {
            return FailReport("Incident.SeverityRequired", "Severity is required.");
        }

        if (!Severity.TryParse(request.Severity, out var severity))
        {
            return FailReport("Incident.SeverityInvalid", "Severity must be Low, Medium, High, or Critical.");
        }

        var id = IncidentId.CreateNew();
        var reportResult = Incident.Report(id, request.Title, severity!, _timeProvider);
        if (reportResult.IsFailure)
        {
            return FailReport(reportResult.Error.Code, reportResult.Error.Message);
        }

        var incident = reportResult.Value;
        await _incidentRepository.AddAsync(incident, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Reported incident {IncidentId} with severity {Severity}",
            incident.Id.Value,
            incident.Severity.Value);

        return Result<IncidentDto>.Success(ToDto(incident));
    }

    public async Task<Result> MitigateIncidentAsync(
        Guid incidentId,
        CancellationToken cancellationToken = default)
    {
        var incident = await _incidentRepository.GetByIdAsync(incidentId, cancellationToken);
        if (incident is null)
        {
            return FailTransition(incidentId, "Mitigate", "Incident.NotFound", $"Incident {incidentId} was not found.");
        }

        var result = incident.MitigateIncident(_timeProvider);
        if (result.IsFailure)
        {
            return FailTransition(incidentId, "Mitigate", result.Error.Code, result.Error.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Mitigated incident {IncidentId}", incidentId);
        return Result.Success();
    }

    public async Task<Result> ResolveIncidentAsync(
        Guid incidentId,
        CancellationToken cancellationToken = default)
    {
        var incident = await _incidentRepository.GetByIdAsync(incidentId, cancellationToken);
        if (incident is null)
        {
            return FailTransition(incidentId, "Resolve", "Incident.NotFound", $"Incident {incidentId} was not found.");
        }

        var result = incident.ResolveIncident(_timeProvider);
        if (result.IsFailure)
        {
            return FailTransition(incidentId, "Resolve", result.Error.Code, result.Error.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Resolved incident {IncidentId}", incidentId);
        return Result.Success();
    }

    public async Task<Result> ReopenIncidentAsync(
        Guid incidentId,
        CancellationToken cancellationToken = default)
    {
        var incident = await _incidentRepository.GetByIdAsync(incidentId, cancellationToken);
        if (incident is null)
        {
            return FailTransition(incidentId, "Reopen", "Incident.NotFound", $"Incident {incidentId} was not found.");
        }

        var result = incident.ReopenIncident(_timeProvider);
        if (result.IsFailure)
        {
            return FailTransition(incidentId, "Reopen", result.Error.Code, result.Error.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Reopened incident {IncidentId}", incidentId);
        return Result.Success();
    }

    public async Task<Result<IncidentDto>> GetIncidentByIdAsync(
        Guid incidentId,
        CancellationToken cancellationToken = default)
    {
        var incident = await _incidentRepository.GetByIdAsync(incidentId, cancellationToken);
        if (incident is null)
        {
            _logger.LogWarning("Incident {IncidentId} was not found", incidentId);
            return Result<IncidentDto>.Failure(Error.Failure("Incident.NotFound", $"Incident {incidentId} was not found."));
        }

        _logger.LogInformation("Retrieved incident {IncidentId}", incidentId);
        return Result<IncidentDto>.Success(ToDto(incident));
    }

    public async Task<Result<PagedResult<IncidentDto>>> GetIncidentsPagedAsync(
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

        IncidentStatus? filter = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!IncidentStatus.TryParse(status, out var parsedStatus))
            {
                return FailList("status must be Open, Mitigated, or Resolved.");
            }

            filter = parsedStatus;
        }

        var paged = await _incidentRepository.GetPagedAsync(filter, pageNumber, pageSize, cancellationToken);
        _logger.LogInformation(
            "Listed incidents page {PageNumber} size {PageSize} total {TotalCount}",
            pageNumber,
            pageSize,
            paged.TotalCount);
        return Result<PagedResult<IncidentDto>>.Success(new PagedResult<IncidentDto>(
            paged.Items.Select(ToDto).ToList().AsReadOnly(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount));
    }

    private Result<IncidentDto> FailReport(string code, string message)
    {
        _logger.LogWarning("Incident report rejected with {ErrorCode}", code);
        return Result<IncidentDto>.Failure(Error.Failure(code, message));
    }

    private Result FailTransition(Guid incidentId, string action, string code, string message)
    {
        _logger.LogWarning(
            "Incident {IncidentId} {Action} rejected with {ErrorCode}",
            incidentId,
            action,
            code);
        return Result.Failure(Error.Failure(code, message));
    }

    private Result<PagedResult<IncidentDto>> FailList(string message)
    {
        _logger.LogWarning("Incident list rejected with {ErrorCode}", "Validation.Error");
        return Result<PagedResult<IncidentDto>>.Failure(Error.Failure("Validation.Error", message));
    }

    private static IncidentDto ToDto(Incident incident) => new(
        incident.Id.Value,
        incident.Title,
        incident.Status.Value,
        incident.Severity.Value,
        incident.CreatedAt,
        incident.UpdatedAt,
        incident.ResolvedAt);
}
