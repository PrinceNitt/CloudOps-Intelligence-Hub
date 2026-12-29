using CloudOps.Application.Dtos;
using CloudOps.Domain.Common;

namespace CloudOps.Application.Interfaces;

public interface IRcaService
{
    Task<Result<RcaReportDto>> GenerateRcaAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<RcaReportDto>>> GetByInvestigationIdAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default);

    Task<Result> ApproveRcaAsync(
        Guid rcaReportId,
        CancellationToken cancellationToken = default);
}
