using CloudOps.Domain.Common;
using CloudOps.Domain.Evidence.Events;
using CloudOps.Domain.Investigations;

namespace CloudOps.Domain.Evidence;

/// <summary>
/// Evidence item collected for an Investigation. References Investigation by id.
/// </summary>
public sealed class EvidenceItem : IAggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public const int MaxTitleLength = 200;
    public const int MaxSummaryLength = 4000;

    private EvidenceItem(
        EvidenceId id,
        InvestigationId investigationId,
        EvidenceSource source,
        string title,
        string summary,
        DateTimeOffset collectedAt)
    {
        Id = id;
        InvestigationId = investigationId;
        Source = source;
        Title = title;
        Summary = summary;
        CollectedAt = collectedAt;
    }

    public EvidenceId Id { get; }
    public InvestigationId InvestigationId { get; }
    public EvidenceSource Source { get; }
    public string Title { get; }
    public string Summary { get; }
    public DateTimeOffset CollectedAt { get; }

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public static Result<EvidenceItem> Collect(
        EvidenceId id,
        InvestigationId investigationId,
        EvidenceSource source,
        string title,
        string summary,
        TimeProvider timeProvider)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<EvidenceItem>.Failure(
                Error.Failure("Evidence.TitleRequired", "Title is required."));
        }

        if (title.Length > MaxTitleLength)
        {
            return Result<EvidenceItem>.Failure(
                Error.Failure("Evidence.TitleTooLong", $"Title must be {MaxTitleLength} characters or fewer."));
        }

        if (string.IsNullOrWhiteSpace(summary))
        {
            return Result<EvidenceItem>.Failure(
                Error.Failure("Evidence.SummaryRequired", "Summary is required."));
        }

        if (summary.Length > MaxSummaryLength)
        {
            return Result<EvidenceItem>.Failure(
                Error.Failure("Evidence.SummaryTooLong", $"Summary must be {MaxSummaryLength} characters or fewer."));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var item = new EvidenceItem(id, investigationId, source, title.Trim(), summary.Trim(), now);
        item._domainEvents.Add(new EvidenceCollected(id, investigationId, source, now));
        return Result<EvidenceItem>.Success(item);
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
