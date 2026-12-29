using CloudOps.Domain.Common;

namespace CloudOps.Domain.Investigations.Events;

/// <summary>
/// Domain event raised when an Investigation is resolved.
/// </summary>
public sealed class InvestigationResolved : IDomainEvent
{
    public InvestigationId InvestigationId { get; }
    public DateTimeOffset OccurredOn { get; }

    public InvestigationResolved(InvestigationId investigationId, DateTimeOffset occurredOn)
    {
        InvestigationId = investigationId;
        OccurredOn = occurredOn;
    }
}
