using CloudOps.Domain.Common;

namespace CloudOps.Domain.Incidents.Events;

/// <summary>
/// Domain event raised when an Incident is resolved.
/// </summary>
public sealed class IncidentResolved : IDomainEvent
{
    public IncidentId IncidentId { get; }
    public DateTimeOffset OccurredOn { get; }

    public IncidentResolved(IncidentId incidentId, DateTimeOffset occurredOn)
    {
        IncidentId = incidentId;
        OccurredOn = occurredOn;
    }
}
