using CloudOps.Domain.Common;

namespace CloudOps.Domain.Investigations.Events;

/// <summary>
/// Domain event raised when Investigation analysis begins.
/// </summary>
public sealed class AnalysisStarted : IDomainEvent
{
    public InvestigationId InvestigationId { get; }
    public DateTimeOffset OccurredOn { get; }

    public AnalysisStarted(InvestigationId investigationId, DateTimeOffset occurredOn)
    {
        InvestigationId = investigationId;
        OccurredOn = occurredOn;
    }
}
