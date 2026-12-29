using CloudOps.Application.Dtos;
using CloudOps.Domain.Evidence;
using CloudOps.Domain.Investigations;

namespace CloudOps.Application.Interfaces;

/// <summary>
/// Produces a root-cause analysis from an Investigation and its collected evidence.
/// Default implementation is deterministic; Azure OpenAI implementations can replace it via DI.
/// </summary>
public interface IRcaAnalyzer
{
    Task<RcaAnalysisOutput> AnalyzeAsync(
        Investigation investigation,
        IReadOnlyList<EvidenceItem> evidence,
        CancellationToken cancellationToken = default);
}
