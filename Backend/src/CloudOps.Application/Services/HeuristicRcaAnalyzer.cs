using CloudOps.Application.Dtos;
using CloudOps.Application.Interfaces;
using CloudOps.Domain.Evidence;
using CloudOps.Domain.Investigations;

namespace CloudOps.Application.Services;

/// <summary>
/// Deterministic evidence-based RCA analyzer used when no external AI model is configured.
/// </summary>
public sealed class HeuristicRcaAnalyzer : IRcaAnalyzer
{
    public Task<RcaAnalysisOutput> AnalyzeAsync(
        Investigation investigation,
        IReadOnlyList<EvidenceItem> evidence,
        CancellationToken cancellationToken = default)
    {
        var sources = evidence
            .Select(e => e.Source.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var confidence = evidence.Count >= 3 && sources.Count >= 2
            ? "High"
            : evidence.Count >= 2
                ? "Medium"
                : "Low";

        var primary = evidence[0];
        var rootCause = $"Primary anomaly observed in {primary.Source.Value}: {primary.Title}";
        if (rootCause.Length > Domain.Rca.RcaReport.MaxRootCauseLength)
        {
            rootCause = rootCause[..Domain.Rca.RcaReport.MaxRootCauseLength];
        }

        var summary = $"Analyzed {evidence.Count} evidence item(s) across source(s) [{string.Join(", ", sources)}] " +
                      $"for investigation '{investigation.Title}'. Lead signal: {primary.Summary}";
        if (summary.Length > Domain.Rca.RcaReport.MaxSummaryLength)
        {
            summary = summary[..Domain.Rca.RcaReport.MaxSummaryLength];
        }

        var actions = sources.Contains("Deployment", StringComparer.OrdinalIgnoreCase)
            ? "1. Verify recent deployment diff and rollback if regression persists. 2. Add alerting on affected metrics."
            : "1. Mitigate active customer impact. 2. Correlate logs and metrics around the anomaly window. 3. Add regression checks.";

        return Task.FromResult(new RcaAnalysisOutput(rootCause, summary, confidence, actions));
    }
}
