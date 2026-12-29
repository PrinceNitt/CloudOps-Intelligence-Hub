using CloudOps.Domain.Common;

namespace CloudOps.Domain.Investigations.Events;

/// <summary>
/// Domain event raised when an Investigation is started.
/// </summary>
public sealed class InvestigationStarted : IDomainEvent
{
    public InvestigationId InvestigationId { get; }
    public DateTimeOffset OccurredOn { get; }

    public InvestigationStarted(InvestigationId investigationId, DateTimeOffset occurredOn)
    {
        InvestigationId = investigationId;
        OccurredOn = occurredOn;
    }
}
