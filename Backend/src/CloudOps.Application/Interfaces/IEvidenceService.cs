using CloudOps.Application.Dtos;
using CloudOps.Domain.Common;

namespace CloudOps.Application.Interfaces;

public interface IEvidenceService
{
    Task<Result<EvidenceDto>> CollectEvidenceAsync(
        Guid investigationId,
        CollectEvidenceRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<EvidenceDto>>> GetByInvestigationIdAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default);
}
