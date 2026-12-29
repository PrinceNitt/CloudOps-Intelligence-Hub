using CloudOps.Domain.Interfaces;
using CloudOps.Domain.Investigations;
using CloudOps.Domain.Rca;
using Microsoft.EntityFrameworkCore;

namespace CloudOps.Infrastructure.Persistence.Repositories;

public class RcaReportRepository : Repository<RcaReport>, IRcaReportRepository
{
    public RcaReportRepository(CloudOpsDbContext context)
        : base(context)
    {
    }

    public async Task<IReadOnlyList<RcaReport>> GetByInvestigationIdAsync(
        InvestigationId investigationId,
        CancellationToken cancellationToken = default)
    {
        return await _context.RcaReports
            .Where(r => r.InvestigationId == investigationId)
            .OrderByDescending(r => r.GeneratedAt)
            .ToListAsync(cancellationToken);
    }
}
