using CloudOps.Domain.Common;
using CloudOps.Domain.Investigations;

namespace CloudOps.Domain.Evidence.Events;

public sealed class EvidenceCollected : IDomainEvent
{
    public EvidenceId EvidenceId { get; }
    public InvestigationId InvestigationId { get; }
    public EvidenceSource Source { get; }
    public DateTimeOffset OccurredOn { get; }

    public EvidenceCollected(
        EvidenceId evidenceId,
        InvestigationId investigationId,
        EvidenceSource source,
        DateTimeOffset occurredOn)
    {
        EvidenceId = evidenceId;
        InvestigationId = investigationId;
        Source = source;
        OccurredOn = occurredOn;
    }
}
