using CloudOps.Application.Dtos;
using CloudOps.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace CloudOps.Http;

public static class EvidenceHttpHandlers
{
    public static Task<IResult> CollectEvidenceAsync(
        HttpContext httpContext,
        IEvidenceService evidenceService,
        Guid investigationId,
        CollectEvidenceRequest? request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return Task.FromResult(ApiResults.ValidationProblem("Validation error", "Request body is required."));
        }

        return DatabaseOperation.ExecuteAsync(
            httpContext,
            () => evidenceService.CollectEvidenceAsync(investigationId, request, cancellationToken),
            result => result.IsFailure
                ? ApiResults.Problem(result.Error, MapStatusCode(result.Error.Code))
                : ApiResults.Created(
                    $"/api/investigations/{investigationId}/evidence/{result.Value!.Id}",
                    result.Value));
    }

    public static Task<IResult> GetByInvestigationIdAsync(
        HttpContext httpContext,
        IEvidenceService evidenceService,
        Guid investigationId,
        CancellationToken cancellationToken)
    {
        return DatabaseOperation.ExecuteAsync(
            httpContext,
            () => evidenceService.GetByInvestigationIdAsync(investigationId, cancellationToken),
            result => result.IsFailure
                ? ApiResults.Problem(result.Error, MapStatusCode(result.Error.Code))
                : ApiResults.Ok(result.Value!));
    }

    private static int MapStatusCode(string errorCode) => errorCode switch
    {
        "Investigation.NotFound" => StatusCodes.Status404NotFound,
        _ => StatusCodes.Status400BadRequest,
    };
}
