using CloudOps.Domain.Common;

namespace CloudOps.Domain.Incidents.Events;

/// <summary>
/// Domain event raised when an Incident is mitigated.
/// </summary>
public sealed class IncidentMitigated : IDomainEvent
{
    public IncidentId IncidentId { get; }
    public DateTimeOffset OccurredOn { get; }

    public IncidentMitigated(IncidentId incidentId, DateTimeOffset occurredOn)
    {
        IncidentId = incidentId;
        OccurredOn = occurredOn;
    }
}
