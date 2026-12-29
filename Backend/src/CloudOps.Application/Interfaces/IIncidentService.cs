using CloudOps.Application.Dtos;
using CloudOps.Domain.Common;

namespace CloudOps.Application.Interfaces;

/// <summary>
/// Application service for Incident use cases.
/// </summary>
public interface IIncidentService
{
    /// <summary>Reports a new Incident.</summary>
    Task<Result<IncidentDto>> ReportIncidentAsync(ReportIncidentRequest request, CancellationToken cancellationToken = default);

    /// <summary>Transitions an Incident from Open to Mitigated.</summary>
    Task<Result> MitigateIncidentAsync(Guid incidentId, CancellationToken cancellationToken = default);

    /// <summary>Transitions an Incident from Mitigated to Resolved.</summary>
    Task<Result> ResolveIncidentAsync(Guid incidentId, CancellationToken cancellationToken = default);

    /// <summary>Reopens a Resolved Incident back to Open.</summary>
    Task<Result> ReopenIncidentAsync(Guid incidentId, CancellationToken cancellationToken = default);

    /// <summary>Gets an Incident by its identifier.</summary>
    Task<Result<IncidentDto>> GetIncidentByIdAsync(Guid incidentId, CancellationToken cancellationToken = default);

    /// <summary>Gets a paginated list of Incidents, optionally filtered by status.</summary>
    Task<Result<PagedResult<IncidentDto>>> GetIncidentsPagedAsync(
        string? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}
