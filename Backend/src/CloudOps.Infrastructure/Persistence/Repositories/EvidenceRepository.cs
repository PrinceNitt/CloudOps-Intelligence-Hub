using CloudOps.Domain.Evidence;
using CloudOps.Domain.Interfaces;
using CloudOps.Domain.Investigations;
using Microsoft.EntityFrameworkCore;

namespace CloudOps.Infrastructure.Persistence.Repositories;

public class EvidenceRepository : Repository<EvidenceItem>, IEvidenceRepository
{
    public EvidenceRepository(CloudOpsDbContext context)
        : base(context)
    {
    }

    public async Task<IReadOnlyList<EvidenceItem>> GetByInvestigationIdAsync(
        InvestigationId investigationId,
        CancellationToken cancellationToken = default)
    {
        return await _context.EvidenceItems
            .Where(e => e.InvestigationId == investigationId)
            .OrderByDescending(e => e.CollectedAt)
            .ToListAsync(cancellationToken);
    }
}
