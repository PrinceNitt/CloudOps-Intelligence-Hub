using CloudOps.Domain.Common;
using CloudOps.Domain.Investigations;

namespace CloudOps.Domain.Rca.Events;

public sealed class RcaReportGenerated : IDomainEvent
{
    public RcaReportId RcaReportId { get; }
    public InvestigationId InvestigationId { get; }
    public RcaConfidence Confidence { get; }
    public DateTimeOffset OccurredOn { get; }

    public RcaReportGenerated(
        RcaReportId rcaReportId,
        InvestigationId investigationId,
        RcaConfidence confidence,
        DateTimeOffset occurredOn)
    {
        RcaReportId = rcaReportId;
        InvestigationId = investigationId;
        Confidence = confidence;
        OccurredOn = occurredOn;
    }
}

public sealed class RcaReportApproved : IDomainEvent
{
    public RcaReportId RcaReportId { get; }
    public DateTimeOffset OccurredOn { get; }

    public RcaReportApproved(RcaReportId rcaReportId, DateTimeOffset occurredOn)
    {
        RcaReportId = rcaReportId;
        OccurredOn = occurredOn;
    }
}
