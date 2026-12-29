using CloudOps.Domain.Common;
using CloudOps.Domain.Incidents.Events;

namespace CloudOps.Domain.Incidents;

/// <summary>
/// Incident aggregate root.
/// Lifecycle: Open → Mitigated → Resolved
/// Reopen: Resolved → Open
/// Resolving or reopening an Incident does not mutate any Investigation aggregate.
/// </summary>
public sealed class Incident : IAggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = new();

    private Incident(
        IncidentId id,
        string title,
        Severity severity,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        Id = id;
        Title = title;
        Severity = severity;
        Status = IncidentStatus.Open;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
        ResolvedAt = null;
    }

    public IncidentId Id { get; }
    public string Title { get; }
    public Severity Severity { get; }
    public IncidentStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }

    public const int MaxTitleLength = 200;

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// Reports a new Incident in the Open state.
    /// </summary>
    public static Result<Incident> Report(
        IncidentId id,
        string title,
        Severity severity,
        TimeProvider timeProvider)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<Incident>.Failure(
                Error.Failure("Incident.TitleRequired", "Title is required."));
        }

        if (title.Length > MaxTitleLength)
        {
            return Result<Incident>.Failure(
                Error.Failure("Incident.TitleTooLong", $"Title must be {MaxTitleLength} characters or fewer."));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var incident = new Incident(id, title, severity, now, now);

        incident._domainEvents.Add(new IncidentReported(id, title, severity, now));

        return Result<Incident>.Success(incident);
    }

    /// <summary>
    /// Transitions the Incident from Open to Mitigated.
    /// </summary>
    public Result MitigateIncident(TimeProvider timeProvider)
    {
        if (Status != IncidentStatus.Open)
        {
            return Result.Failure(Error.Failure("Incident.AlreadyMitigated",
                $"Incident {Id} cannot be mitigated because it is in {Status.Value} state."));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        Status = IncidentStatus.Mitigated;
        UpdatedAt = now;

        _domainEvents.Add(new IncidentMitigated(Id, now));

        return Result.Success();
    }

    /// <summary>
    /// Transitions the Incident from Mitigated to Resolved.
    /// Sets ResolvedAt. Does not mutate any Investigation aggregate.
    /// </summary>
    public Result ResolveIncident(TimeProvider timeProvider)
    {
        if (Status != IncidentStatus.Mitigated)
        {
            return Result.Failure(Error.Failure("Incident.NotMitigated",
                $"Incident {Id} cannot be resolved because it is in {Status.Value} state."));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        Status = IncidentStatus.Resolved;
        UpdatedAt = now;
        ResolvedAt = now;

        _domainEvents.Add(new IncidentResolved(Id, now));

        return Result.Success();
    }

    /// <summary>
    /// Reopens a Resolved Incident by transitioning back to Open.
    /// Clears ResolvedAt. Does not mutate any Investigation aggregate.
    /// </summary>
    public Result ReopenIncident(TimeProvider timeProvider)
    {
        if (Status != IncidentStatus.Resolved)
        {
            return Result.Failure(Error.Failure("Incident.NotResolved",
                $"Incident {Id} cannot be reopened because it is in {Status.Value} state."));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        Status = IncidentStatus.Open;
        UpdatedAt = now;
        ResolvedAt = null;

        _domainEvents.Add(new IncidentReopened(Id, now));

        return Result.Success();
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
