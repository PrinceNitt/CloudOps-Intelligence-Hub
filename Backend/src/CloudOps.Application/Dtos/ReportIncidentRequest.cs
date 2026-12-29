namespace CloudOps.Application.Dtos;

/// <summary>
/// Request to report a new Incident.
/// </summary>
public record ReportIncidentRequest(string Title, string Severity);
