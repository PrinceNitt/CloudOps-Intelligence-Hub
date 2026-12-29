using CloudOps.Domain.Common;
using CloudOps.Domain.Incidents;
using CloudOps.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CloudOps.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core repository for the Incident aggregate.
/// </summary>
public class IncidentRepository : Repository<Incident>, IIncidentRepository
{
    public IncidentRepository(CloudOpsDbContext context)
        : base(context)
    {
    }

    public async Task<IReadOnlyList<Incident>> GetByStatusAsync(
        IncidentStatus status,
        CancellationToken cancellationToken = default)
    {
        return await _context.Incidents
            .Where(i => i.Status == status)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<Incident>> GetPagedAsync(
        IncidentStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Incidents.AsQueryable();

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

        return new PagedResult<Incident>(items, pageNumber, pageSize, totalCount);
    }
}
