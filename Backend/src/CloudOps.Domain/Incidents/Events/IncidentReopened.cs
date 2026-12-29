using CloudOps.Domain.Common;

namespace CloudOps.Domain.Incidents.Events;

/// <summary>
/// Domain event raised when an Incident is reopened.
/// </summary>
public sealed class IncidentReopened : IDomainEvent
{
    public IncidentId IncidentId { get; }
    public DateTimeOffset OccurredOn { get; }

    public IncidentReopened(IncidentId incidentId, DateTimeOffset occurredOn)
    {
        IncidentId = incidentId;
        OccurredOn = occurredOn;
    }
}
