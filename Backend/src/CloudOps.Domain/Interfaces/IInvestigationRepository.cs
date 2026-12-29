namespace CloudOps.Domain.Interfaces;

using CloudOps.Domain.Common;
using CloudOps.Domain.Incidents;
using CloudOps.Domain.Investigations;

/// <summary>
/// Investigation-specific repository contract.
/// </summary>
public interface IInvestigationRepository : IRepository<Investigation>
{
    Task<IReadOnlyList<Investigation>> GetByRelatedIncidentIdAsync(
        IncidentId incidentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Investigation>> GetByStatusAsync(
        InvestigationStatus status,
        CancellationToken cancellationToken = default);

    Task<PagedResult<Investigation>> GetPagedAsync(
        InvestigationStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}
