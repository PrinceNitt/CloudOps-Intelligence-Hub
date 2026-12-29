using CloudOps.Domain.Evidence;
using CloudOps.Domain.Investigations;

namespace CloudOps.Domain.Interfaces;

public interface IEvidenceRepository : IRepository<EvidenceItem>
{
    Task<IReadOnlyList<EvidenceItem>> GetByInvestigationIdAsync(
        InvestigationId investigationId,
        CancellationToken cancellationToken = default);
}
