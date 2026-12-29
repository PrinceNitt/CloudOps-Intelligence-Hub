using CloudOps.Domain.Common;
using CloudOps.Domain.Incidents;
using CloudOps.Domain.Investigations;
using CloudOps.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CloudOps.Infrastructure.Persistence.Repositories;
/// <summary>
/// EF Core repository for the Investigation aggregate.
/// </summary>
public class InvestigationRepository : Repository<Investigation>, IInvestigationRepository
{
    public InvestigationRepository(CloudOpsDbContext context)
        : base(context)
    {
    }

    public async Task<IReadOnlyList<Investigation>> GetByRelatedIncidentIdAsync(
        IncidentId incidentId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Investigations
            .Where(i => i.RelatedIncidentId == incidentId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Investigation>> GetByStatusAsync(
        InvestigationStatus status,
        CancellationToken cancellationToken = default)
    {
        return await _context.Investigations
            .Where(i => i.Status == status)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<Investigation>> GetPagedAsync(
        InvestigationStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Investigations.AsQueryable();

        if (status is not null)
        {
            query = query.Where(i => i.Status == status);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .AsNoTracking()
            .OrderByDescending(i => i.CreatedAt)
            .ThenBy(i => i.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Investigation>(items, pageNumber, pageSize, totalCount);
    }
}
