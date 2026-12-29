using CloudOps.Application.Dtos;
using CloudOps.Domain.Common;

namespace CloudOps.Application.Interfaces;

/// <summary>
/// Application service for Investigation use cases.
/// </summary>
public interface IInvestigationService
{
    /// <summary>Creates a new Investigation.</summary>
    Task<Result<InvestigationDto>> CreateInvestigationAsync(CreateInvestigationRequest request, CancellationToken cancellationToken = default);

    /// <summary>Transitions an Investigation from New to Collecting.</summary>
    Task<Result> StartInvestigationAsync(Guid investigationId, CancellationToken cancellationToken = default);

    /// <summary>Transitions an Investigation from Collecting to Analyzing.</summary>
    Task<Result> BeginAnalysisAsync(Guid investigationId, CancellationToken cancellationToken = default);

    /// <summary>Transitions an Investigation from Analyzing to Resolved.</summary>
    Task<Result> ResolveInvestigationAsync(Guid investigationId, CancellationToken cancellationToken = default);

    /// <summary>Reopens a Resolved Investigation back to Analyzing.</summary>
    Task<Result> ReopenInvestigationAsync(Guid investigationId, CancellationToken cancellationToken = default);

    /// <summary>Gets an Investigation by its identifier.</summary>
    Task<Result<InvestigationDto>> GetInvestigationByIdAsync(Guid investigationId, CancellationToken cancellationToken = default);

    /// <summary>Gets a paginated list of Investigations, optionally filtered by status.</summary>
    Task<Result<PagedResult<InvestigationDto>>> GetInvestigationsPagedAsync(
        string? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}
