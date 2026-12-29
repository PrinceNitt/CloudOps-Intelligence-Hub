namespace CloudOps.Application.Dtos;

public record RcaReportDto(
    Guid Id,
    Guid InvestigationId,
    string RootCause,
    string Summary,
    string Confidence,
    string RecommendedActions,
    DateTimeOffset GeneratedAt,
    bool IsApproved,
    DateTimeOffset? ApprovedAt);

public record RcaAnalysisOutput(
    string RootCause,
    string Summary,
    string Confidence,
    string RecommendedActions);
