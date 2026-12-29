using CloudOps.Domain.Common;

namespace CloudOps.Domain.Incidents.Events;

/// <summary>
/// Domain event raised when a new Incident is reported.
/// </summary>
public sealed class IncidentReported : IDomainEvent
{
    public IncidentId IncidentId { get; }
    public string Title { get; }
    public Severity Severity { get; }
    public DateTimeOffset OccurredOn { get; }

    public IncidentReported(
        IncidentId incidentId,
        string title,
        Severity severity,
        DateTimeOffset occurredOn)
    {
        IncidentId = incidentId;
        Title = title;
        Severity = severity;
        OccurredOn = occurredOn;
    }
}
