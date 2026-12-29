namespace CloudOps.Application.Dtos;

/// <summary>
/// Data transfer object for an Incident aggregate, used by application services.
/// </summary>
public record IncidentDto(
    Guid Id,
    string Title,
    string Status,
    string Severity,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ResolvedAt);
