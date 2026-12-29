using CloudOps.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace CloudOps.Http;

public static class RcaHttpHandlers
{
    public static Task<IResult> GenerateRcaAsync(
        HttpContext httpContext,
        IRcaService rcaService,
        Guid investigationId,
        CancellationToken cancellationToken)
    {
        return DatabaseOperation.ExecuteAsync(
            httpContext,
            () => rcaService.GenerateRcaAsync(investigationId, cancellationToken),
            result => result.IsFailure
                ? ApiResults.Problem(result.Error, MapStatusCode(result.Error.Code))
                : ApiResults.Created(
                    $"/api/investigations/{investigationId}/rca/{result.Value!.Id}",
                    result.Value));
    }

    public static Task<IResult> GetByInvestigationIdAsync(
        HttpContext httpContext,
        IRcaService rcaService,
        Guid investigationId,
        CancellationToken cancellationToken)
    {
        return DatabaseOperation.ExecuteAsync(
            httpContext,
            () => rcaService.GetByInvestigationIdAsync(investigationId, cancellationToken),
            result => result.IsFailure
                ? ApiResults.Problem(result.Error, MapStatusCode(result.Error.Code))
                : ApiResults.Ok(result.Value!));
    }

    public static Task<IResult> ApproveRcaAsync(
        HttpContext httpContext,
        IRcaService rcaService,
        Guid rcaReportId,
        CancellationToken cancellationToken)
    {
        return DatabaseOperation.ExecuteAsync(
            httpContext,
            () => rcaService.ApproveRcaAsync(rcaReportId, cancellationToken),
            result => result.IsFailure
                ? ApiResults.Problem(result.Error, MapStatusCode(result.Error.Code))
                : ApiResults.NoContent());
    }

    private static int MapStatusCode(string errorCode) => errorCode switch
    {
        "Investigation.NotFound" or "Rca.NotFound" => StatusCodes.Status404NotFound,
        "Rca.AlreadyApproved" or "Rca.NoEvidence" => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest,
    };
}
