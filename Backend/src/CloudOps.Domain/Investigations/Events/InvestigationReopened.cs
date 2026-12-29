using CloudOps.Domain.Common;

namespace CloudOps.Domain.Investigations.Events;

/// <summary>
/// Domain event raised when an Investigation is reopened.
/// </summary>
public sealed class InvestigationReopened : IDomainEvent
{
    public InvestigationId InvestigationId { get; }
    public DateTimeOffset OccurredOn { get; }

    public InvestigationReopened(InvestigationId investigationId, DateTimeOffset occurredOn)
    {
        InvestigationId = investigationId;
        OccurredOn = occurredOn;
    }
}
