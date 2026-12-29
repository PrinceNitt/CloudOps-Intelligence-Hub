using CloudOps.Application.Dtos;
using CloudOps.Application.Interfaces;
using CloudOps.Domain.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CloudOps.Http;

/// <summary>
/// Shared Investigation HTTP handlers used by CloudOps.Functions.
/// Business rules stay in <see cref="IInvestigationService"/>.
/// </summary>
public static class InvestigationHttpHandlers
{
    public static async Task<IResult> CreateInvestigation(
        HttpContext httpContext,
        [FromBody] CreateInvestigationRequest request,
        IInvestigationService investigationService,
        CancellationToken cancellationToken)
    {
        return await DatabaseOperation.ExecuteAsync(
            httpContext,
            async () => await investigationService.CreateInvestigationAsync(request, cancellationToken),
            result => result.IsFailure
                ? MapCreateInvestigationError(result.Error)
                : ApiResults.Created($"/api/investigations/{result.Value!.Id}", result.Value));
    }

    public static async Task<IResult> GetInvestigationById(
        HttpContext httpContext,
        Guid id,
        IInvestigationService investigationService,
        CancellationToken cancellationToken)
    {
        return await DatabaseOperation.ExecuteAsync(
            httpContext,
            async () => await investigationService.GetInvestigationByIdAsync(id, cancellationToken),
            result => result.IsSuccess
                ? ApiResults.Ok(result.Value!)
                : ApiResults.Problem(result.Error, StatusCodes.Status404NotFound));
    }

    public static async Task<IResult> GetInvestigationsPaged(
        HttpContext httpContext,
        string? status,
        int pageNumber,
        int pageSize,
        IInvestigationService investigationService,
        CancellationToken cancellationToken)
    {
        return await DatabaseOperation.ExecuteAsync(
            httpContext,
            async () => await investigationService.GetInvestigationsPagedAsync(status, pageNumber, pageSize, cancellationToken),
            result => result.IsSuccess
                ? ApiResults.Ok(result.Value!)
                : ApiResults.Problem(result.Error, StatusCodes.Status400BadRequest));
    }

    public static async Task<IResult> StartInvestigation(
        HttpContext httpContext,
        Guid id,
        IInvestigationService investigationService,
        CancellationToken cancellationToken)
    {
        return await DatabaseOperation.ExecuteAsync(
            httpContext,
            async () => await investigationService.StartInvestigationAsync(id, cancellationToken),
            result => result.IsSuccess
                ? ApiResults.NoContent()
                : MapInvestigationStateTransitionError(result.Error));
    }

    public static async Task<IResult> BeginAnalysis(
        HttpContext httpContext,
        Guid id,
        IInvestigationService investigationService,
        CancellationToken cancellationToken)
    {
        return await DatabaseOperation.ExecuteAsync(
            httpContext,
            async () => await investigationService.BeginAnalysisAsync(id, cancellationToken),
            result => result.IsSuccess
                ? ApiResults.NoContent()
                : MapInvestigationStateTransitionError(result.Error));
    }

    public static async Task<IResult> ResolveInvestigation(
        HttpContext httpContext,
        Guid id,
        IInvestigationService investigationService,
        CancellationToken cancellationToken)
    {
        return await DatabaseOperation.ExecuteAsync(
            httpContext,
            async () => await investigationService.ResolveInvestigationAsync(id, cancellationToken),
            result => result.IsSuccess
                ? ApiResults.NoContent()
                : MapInvestigationStateTransitionError(result.Error));
    }

    public static async Task<IResult> ReopenInvestigation(
        HttpContext httpContext,
        Guid id,
        IInvestigationService investigationService,
        CancellationToken cancellationToken)
    {
        return await DatabaseOperation.ExecuteAsync(
            httpContext,
            async () => await investigationService.ReopenInvestigationAsync(id, cancellationToken),
            result => result.IsSuccess
                ? ApiResults.NoContent()
                : MapInvestigationStateTransitionError(result.Error));
    }

    public static IResult MapCreateInvestigationError(Error error)
    {
        return error.Code == "Investigation.RelatedIncidentNotFound"
            ? ApiResults.Problem(error, StatusCodes.Status404NotFound)
            : ApiResults.Problem(error, StatusCodes.Status400BadRequest);
    }

    public static IResult MapInvestigationStateTransitionError(Error error)
    {
        return error.Code switch
        {
            "Investigation.NotFound" => ApiResults.Problem(error, StatusCodes.Status404NotFound),
            "Investigation.AlreadyStarted" => ApiResults.Problem(error, StatusCodes.Status409Conflict),
            "Investigation.NotCollecting" => ApiResults.Problem(error, StatusCodes.Status409Conflict),
            "Investigation.NotStarted" => ApiResults.Problem(error, StatusCodes.Status409Conflict),
            "Investigation.NotResolved" => ApiResults.Problem(error, StatusCodes.Status409Conflict),
            _ => ApiResults.Problem(error, StatusCodes.Status400BadRequest)
        };
    }
}
