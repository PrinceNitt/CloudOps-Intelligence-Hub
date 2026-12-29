using CloudOps.Application.Dtos;
using CloudOps.Application.Interfaces;
using CloudOps.Domain.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CloudOps.Http;

/// <summary>
/// Shared Incident HTTP handlers used by CloudOps.Functions.
/// Business rules stay in <see cref="IIncidentService"/>.
/// </summary>
public static class IncidentHttpHandlers
{
    public static async Task<IResult> ReportIncident(
        HttpContext httpContext,
        [FromBody] ReportIncidentRequest request,
        IIncidentService incidentService,
        CancellationToken cancellationToken)
    {
        return await DatabaseOperation.ExecuteAsync(
            httpContext,
            async () => await incidentService.ReportIncidentAsync(request, cancellationToken),
            result => result.IsFailure
                ? ApiResults.Problem(result.Error, StatusCodes.Status400BadRequest)
                : ApiResults.Created($"/api/incidents/{result.Value!.Id}", result.Value));
    }

    public static async Task<IResult> GetIncidentById(
        HttpContext httpContext,
        Guid id,
        IIncidentService incidentService,
        CancellationToken cancellationToken)
    {
        return await DatabaseOperation.ExecuteAsync(
            httpContext,
            async () => await incidentService.GetIncidentByIdAsync(id, cancellationToken),
            result => result.IsFailure
                ? ApiResults.Problem(result.Error, StatusCodes.Status404NotFound)
                : ApiResults.Ok(result.Value!));
    }

    public static async Task<IResult> GetIncidentsPaged(
        HttpContext httpContext,
        string? status,
        int pageNumber,
        int pageSize,
        IIncidentService incidentService,
        CancellationToken cancellationToken)
    {
        return await DatabaseOperation.ExecuteAsync(
            httpContext,
            async () => await incidentService.GetIncidentsPagedAsync(status, pageNumber, pageSize, cancellationToken),
            result => result.IsFailure
                ? ApiResults.Problem(result.Error, StatusCodes.Status400BadRequest)
                : ApiResults.Ok(result.Value!));
    }

    public static async Task<IResult> MitigateIncident(
        HttpContext httpContext,
        Guid id,
        IIncidentService incidentService,
        CancellationToken cancellationToken)
    {
        return await DatabaseOperation.ExecuteAsync(
            httpContext,
            async () => await incidentService.MitigateIncidentAsync(id, cancellationToken),
            result => result.IsFailure
                ? MapIncidentStateTransitionError(result.Error)
                : ApiResults.NoContent());
    }

    public static async Task<IResult> ResolveIncident(
        HttpContext httpContext,
        Guid id,
        IIncidentService incidentService,
        CancellationToken cancellationToken)
    {
        return await DatabaseOperation.ExecuteAsync(
            httpContext,
            async () => await incidentService.ResolveIncidentAsync(id, cancellationToken),
            result => result.IsFailure
                ? MapIncidentStateTransitionError(result.Error)
                : ApiResults.NoContent());
    }

    public static async Task<IResult> ReopenIncident(
        HttpContext httpContext,
        Guid id,
        IIncidentService incidentService,
        CancellationToken cancellationToken)
    {
        return await DatabaseOperation.ExecuteAsync(
            httpContext,
            async () => await incidentService.ReopenIncidentAsync(id, cancellationToken),
            result => result.IsFailure
                ? MapIncidentStateTransitionError(result.Error)
                : ApiResults.NoContent());
    }

    public static IResult MapIncidentStateTransitionError(Error error)
    {
        return error.Code switch
        {
            "Incident.NotFound" => ApiResults.Problem(error, StatusCodes.Status404NotFound),
            "Incident.AlreadyMitigated" => ApiResults.Problem(error, StatusCodes.Status409Conflict),
            "Incident.NotMitigated" => ApiResults.Problem(error, StatusCodes.Status409Conflict),
            "Incident.NotResolved" => ApiResults.Problem(error, StatusCodes.Status409Conflict),
            _ => ApiResults.Problem(error, StatusCodes.Status400BadRequest)
        };
    }
}
