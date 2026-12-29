namespace CloudOps.Application.Dtos;

public record CollectEvidenceRequest(string Source, string Title, string Summary);

public record EvidenceDto(
    Guid Id,
    Guid InvestigationId,
    string Source,
    string Title,
    string Summary,
    DateTimeOffset CollectedAt);
