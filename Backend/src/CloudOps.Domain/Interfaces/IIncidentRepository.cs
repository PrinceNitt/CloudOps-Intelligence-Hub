namespace CloudOps.Domain.Interfaces;

using CloudOps.Domain.Common;
using CloudOps.Domain.Incidents;

/// <summary>
/// Incident-specific repository contract.
/// </summary>
public interface IIncidentRepository : IRepository<Incident>
{
    Task<IReadOnlyList<Incident>> GetByStatusAsync(IncidentStatus status, CancellationToken cancellationToken = default);

    Task<PagedResult<Incident>> GetPagedAsync(
        IncidentStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}
