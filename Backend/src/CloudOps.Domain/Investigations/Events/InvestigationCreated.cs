using CloudOps.Domain.Common;
using CloudOps.Domain.Incidents;

namespace CloudOps.Domain.Investigations.Events;

/// <summary>
/// Domain event raised when a new Investigation is created.
/// </summary>
public sealed class InvestigationCreated : IDomainEvent
{
    public InvestigationId InvestigationId { get; }
    public string Title { get; }
    public IncidentId? RelatedIncidentId { get; }
    public DateTimeOffset OccurredOn { get; }

    public InvestigationCreated(
        InvestigationId investigationId,
        string title,
        IncidentId? relatedIncidentId,
        DateTimeOffset occurredOn)
    {
        InvestigationId = investigationId;
        Title = title;
        RelatedIncidentId = relatedIncidentId;
        OccurredOn = occurredOn;
    }
}
