using CloudOps.Domain.Common;
using CloudOps.Domain.Incidents;
using CloudOps.Domain.Investigations.Events;

namespace CloudOps.Domain.Investigations;

/// <summary>
/// Investigation aggregate root.
/// Lifecycle: New → Collecting → Analyzing → Resolved
/// Reopen: Resolved → Analyzing
/// Resolving or reopening an Investigation does not mutate any Incident aggregate.
/// </summary>
public sealed class Investigation : IAggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = new();

    private Investigation(
        InvestigationId id,
        IncidentId? relatedIncidentId,
        string title,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        Id = id;
        RelatedIncidentId = relatedIncidentId;
        Title = title;
        Status = InvestigationStatus.New;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
        ResolvedAt = null;
    }

    public InvestigationId Id { get; }
    public IncidentId? RelatedIncidentId { get; }
    public string Title { get; }
    public InvestigationStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }

    public const int MaxTitleLength = 200;

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// Creates a new Investigation in the New state.
    /// </summary>
    public static Result<Investigation> Create(
        InvestigationId id,
        IncidentId? relatedIncidentId,
        string title,
        TimeProvider timeProvider)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<Investigation>.Failure(
                Error.Failure("Investigation.TitleRequired", "Title is required."));
        }

        if (title.Length > MaxTitleLength)
        {
            return Result<Investigation>.Failure(
                Error.Failure("Investigation.TitleTooLong", $"Title must be {MaxTitleLength} characters or fewer."));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var investigation = new Investigation(id, relatedIncidentId, title, now, now);

        investigation._domainEvents.Add(new InvestigationCreated(id, title, relatedIncidentId, now));

        return Result<Investigation>.Success(investigation);
    }

    /// <summary>
    /// Transitions the Investigation from New to Collecting.
    /// </summary>
    public Result StartInvestigation(TimeProvider timeProvider)
    {
        if (Status == InvestigationStatus.Collecting)
        {
            return Result.Failure(Error.Failure("Investigation.AlreadyStarted",
                $"Investigation {Id} cannot be started because it is in {Status.Value} state."));
        }

        if (Status != InvestigationStatus.New)
        {
            return Result.Failure(Error.Failure("Investigation.NotCollecting",
                $"Investigation {Id} cannot be started because it is in {Status.Value} state."));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        Status = InvestigationStatus.Collecting;
        UpdatedAt = now;

        _domainEvents.Add(new InvestigationStarted(Id, now));

        return Result.Success();
    }

    /// <summary>
    /// Transitions the Investigation from Collecting to Analyzing.
    /// </summary>
    public Result BeginAnalysis(TimeProvider timeProvider)
    {
        if (Status != InvestigationStatus.Collecting)
        {
            return Result.Failure(Error.Failure("Investigation.NotCollecting",
                $"Investigation {Id} cannot begin analysis because it is in {Status.Value} state."));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        Status = InvestigationStatus.Analyzing;
        UpdatedAt = now;

        _domainEvents.Add(new AnalysisStarted(Id, now));

        return Result.Success();
    }

    /// <summary>
    /// Transitions the Investigation from Analyzing to Resolved.
    /// Sets ResolvedAt. Does not mutate any Incident aggregate.
    /// </summary>
    public Result ResolveInvestigation(TimeProvider timeProvider)
    {
        if (Status != InvestigationStatus.Analyzing)
        {
            return Result.Failure(Error.Failure("Investigation.NotStarted",
                $"Investigation {Id} cannot be resolved because it is in {Status.Value} state."));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        Status = InvestigationStatus.Resolved;
        UpdatedAt = now;
        ResolvedAt = now;

        _domainEvents.Add(new InvestigationResolved(Id, now));

        return Result.Success();
    }

    /// <summary>
    /// Reopens a Resolved Investigation by transitioning to Analyzing.
    /// Clears ResolvedAt. Does not mutate any Incident aggregate.
    /// </summary>
    public Result ReopenInvestigation(TimeProvider timeProvider)
    {
        if (Status != InvestigationStatus.Resolved)
        {
            return Result.Failure(Error.Failure("Investigation.NotResolved",
                $"Investigation {Id} cannot be reopened because it is in {Status.Value} state."));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        Status = InvestigationStatus.Analyzing;
        UpdatedAt = now;
        ResolvedAt = null;

        _domainEvents.Add(new InvestigationReopened(Id, now));

        return Result.Success();
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
