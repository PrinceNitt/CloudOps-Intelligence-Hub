using CloudOps.Application.Dtos;
using CloudOps.Application.Interfaces;
using CloudOps.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;

namespace CloudOps.Functions.Functions;

public class EvidenceFunctions
{
    private readonly IEvidenceService _evidenceService;

    public EvidenceFunctions(IEvidenceService evidenceService)
    {
        _evidenceService = evidenceService;
    }

    [Function("CollectEvidence")]
    public async Task<IResult> CollectEvidence(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/investigations/{investigationId:guid}/evidence")]
        HttpRequest req,
        Guid investigationId,
        CancellationToken cancellationToken)
    {
        var request = await HttpRequestParsing.ReadJsonAsync<CollectEvidenceRequest>(req, cancellationToken);
        if (request is null)
        {
            return ApiResults.ValidationProblem("Validation error", "Request body is required.");
        }

        return await EvidenceHttpHandlers.CollectEvidenceAsync(
            req.HttpContext,
            _evidenceService,
            investigationId,
            request,
            cancellationToken);
    }

    [Function("GetEvidenceByInvestigation")]
    public Task<IResult> GetEvidenceByInvestigation(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/investigations/{investigationId:guid}/evidence")]
        HttpRequest req,
        Guid investigationId,
        CancellationToken cancellationToken)
    {
        return EvidenceHttpHandlers.GetByInvestigationIdAsync(
            req.HttpContext,
            _evidenceService,
            investigationId,
            cancellationToken);
    }
}
