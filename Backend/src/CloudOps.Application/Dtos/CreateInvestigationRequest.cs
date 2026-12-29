namespace CloudOps.Application.Dtos;

/// <summary>
/// Request to create a new Investigation.
/// </summary>
public record CreateInvestigationRequest(string Title, Guid? RelatedIncidentId);
