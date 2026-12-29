using CloudOps.Domain.Investigations;
using CloudOps.Domain.Rca;

namespace CloudOps.Domain.Interfaces;

public interface IRcaReportRepository : IRepository<RcaReport>
{
    Task<IReadOnlyList<RcaReport>> GetByInvestigationIdAsync(
        InvestigationId investigationId,
        CancellationToken cancellationToken = default);
}
