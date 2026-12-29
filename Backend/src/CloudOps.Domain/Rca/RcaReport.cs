using CloudOps.Domain.Common;
using CloudOps.Domain.Investigations;
using CloudOps.Domain.Rca.Events;

namespace CloudOps.Domain.Rca;

/// <summary>
/// Root-Cause Analysis report generated for an Investigation.
/// </summary>
public sealed class RcaReport : IAggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public const int MaxRootCauseLength = 1000;
    public const int MaxSummaryLength = 4000;
    public const int MaxRecommendedActionsLength = 4000;

    private RcaReport(
        RcaReportId id,
        InvestigationId investigationId,
        string rootCause,
        string summary,
        RcaConfidence confidence,
        string recommendedActions,
        DateTimeOffset generatedAt)
    {
        Id = id;
        InvestigationId = investigationId;
        RootCause = rootCause;
        Summary = summary;
        Confidence = confidence;
        RecommendedActions = recommendedActions;
        GeneratedAt = generatedAt;
        IsApproved = false;
        ApprovedAt = null;
    }

    public RcaReportId Id { get; }
    public InvestigationId InvestigationId { get; }
    public string RootCause { get; }
    public string Summary { get; }
    public RcaConfidence Confidence { get; }
    public string RecommendedActions { get; }
    public DateTimeOffset GeneratedAt { get; }
    public bool IsApproved { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public static Result<RcaReport> Generate(
        RcaReportId id,
        InvestigationId investigationId,
        string rootCause,
        string summary,
        RcaConfidence confidence,
        string recommendedActions,
        TimeProvider timeProvider)
    {
        if (string.IsNullOrWhiteSpace(rootCause))
        {
            return Result<RcaReport>.Failure(
                Error.Failure("Rca.RootCauseRequired", "RootCause is required."));
        }

        if (rootCause.Length > MaxRootCauseLength)
        {
            return Result<RcaReport>.Failure(
                Error.Failure("Rca.RootCauseTooLong", $"RootCause must be {MaxRootCauseLength} characters or fewer."));
        }

        if (string.IsNullOrWhiteSpace(summary))
        {
            return Result<RcaReport>.Failure(
                Error.Failure("Rca.SummaryRequired", "Summary is required."));
        }

        if (summary.Length > MaxSummaryLength)
        {
            return Result<RcaReport>.Failure(
                Error.Failure("Rca.SummaryTooLong", $"Summary must be {MaxSummaryLength} characters or fewer."));
        }

        var actions = recommendedActions?.Trim() ?? string.Empty;
        if (actions.Length > MaxRecommendedActionsLength)
        {
            return Result<RcaReport>.Failure(
                Error.Failure("Rca.RecommendedActionsTooLong", $"RecommendedActions must be {MaxRecommendedActionsLength} characters or fewer."));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var report = new RcaReport(id, investigationId, rootCause.Trim(), summary.Trim(), confidence, actions, now);
        report._domainEvents.Add(new RcaReportGenerated(id, investigationId, confidence, now));
        return Result<RcaReport>.Success(report);
    }

    public Result Approve(TimeProvider timeProvider)
    {
        if (IsApproved)
        {
            return Result.Failure(
                Error.Failure("Rca.AlreadyApproved", $"RCA report {Id} is already approved."));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        IsApproved = true;
        ApprovedAt = now;
        _domainEvents.Add(new RcaReportApproved(Id, now));
        return Result.Success();
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
