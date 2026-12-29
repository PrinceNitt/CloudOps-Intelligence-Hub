namespace CloudOps.Application.Dtos;

/// <summary>
/// Data transfer object for an Investigation aggregate, used by application services.
/// </summary>
public record InvestigationDto(
    Guid Id,
    Guid? RelatedIncidentId,
    string Title,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ResolvedAt);
