using CloudOps.Application.Interfaces;
using CloudOps.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;

namespace CloudOps.Functions.Functions;

public class RcaFunctions
{
    private readonly IRcaService _rcaService;

    public RcaFunctions(IRcaService rcaService)
    {
        _rcaService = rcaService;
    }

    [Function("GenerateRca")]
    public Task<IResult> GenerateRca(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/investigations/{investigationId:guid}/rca")]
        HttpRequest req,
        Guid investigationId,
        CancellationToken cancellationToken)
    {
        return RcaHttpHandlers.GenerateRcaAsync(
            req.HttpContext,
            _rcaService,
            investigationId,
            cancellationToken);
    }

    [Function("GetRcaByInvestigation")]
    public Task<IResult> GetRcaByInvestigation(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/investigations/{investigationId:guid}/rca")]
        HttpRequest req,
        Guid investigationId,
        CancellationToken cancellationToken)
    {
        return RcaHttpHandlers.GetByInvestigationIdAsync(
            req.HttpContext,
            _rcaService,
            investigationId,
            cancellationToken);
    }

    [Function("ApproveRca")]
    public Task<IResult> ApproveRca(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/rca/{id:guid}/approve")]
        HttpRequest req,
        Guid id,
        CancellationToken cancellationToken)
    {
        return RcaHttpHandlers.ApproveRcaAsync(
            req.HttpContext,
            _rcaService,
            id,
            cancellationToken);
    }
}
