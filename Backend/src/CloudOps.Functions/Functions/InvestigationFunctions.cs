using CloudOps.Application.Dtos;
using CloudOps.Application.Interfaces;
using CloudOps.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;

namespace CloudOps.Functions.Functions;

/// <summary>
/// Investigation HTTP triggers for the Functions business API host.
/// Handlers are shared through <see cref="InvestigationHttpHandlers"/>.
/// Application services are constructor-injected; isolated-worker method
/// parameters are reserved for trigger and binding values.
/// </summary>
public class InvestigationFunctions
{
    private readonly IInvestigationService _investigationService;

    public InvestigationFunctions(IInvestigationService investigationService)
    {
        _investigationService = investigationService;
    }

    [Function("CreateInvestigation")]
    public async Task<IResult> CreateInvestigation(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/investigations")]
        HttpRequest req,
        CancellationToken cancellationToken)
    {
        var request = await HttpRequestParsing.ReadJsonAsync<CreateInvestigationRequest>(req, cancellationToken);
        if (request is null)
        {
            return ApiResults.ValidationProblem("Validation error", "Request body is required.");
        }

        return await InvestigationHttpHandlers.CreateInvestigation(
            req.HttpContext,
            request,
            _investigationService,
            cancellationToken);
    }

    [Function("GetInvestigationById")]
    public Task<IResult> GetInvestigationById(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/investigations/{id:guid}")]
        HttpRequest req,
        Guid id,
        CancellationToken cancellationToken)
    {
        return InvestigationHttpHandlers.GetInvestigationById(
            req.HttpContext,
            id,
            _investigationService,
            cancellationToken);
    }

    [Function("GetInvestigationsPaged")]
    public Task<IResult> GetInvestigationsPaged(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/investigations")]
        HttpRequest req,
        CancellationToken cancellationToken)
    {
        var status = HttpRequestParsing.ReadOptionalStatus(req);

        if (!HttpRequestParsing.TryReadPaging(req, out var pageNumber, out var pageSize))
        {
            return Task.FromResult(ApiResults.ValidationProblem(
                "Validation error",
                "pageNumber and pageSize are required."));
        }

        return InvestigationHttpHandlers.GetInvestigationsPaged(
            req.HttpContext,
            status,
            pageNumber,
            pageSize,
            _investigationService,
            cancellationToken);
    }

    [Function("StartInvestigation")]
    public Task<IResult> StartInvestigation(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/investigations/{id:guid}/start")]
        HttpRequest req,
        Guid id,
        CancellationToken cancellationToken)
    {
        return InvestigationHttpHandlers.StartInvestigation(
            req.HttpContext,
            id,
            _investigationService,
            cancellationToken);
    }

    [Function("BeginAnalysis")]
    public Task<IResult> BeginAnalysis(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/investigations/{id:guid}/analyze")]
        HttpRequest req,
        Guid id,
        CancellationToken cancellationToken)
    {
        return InvestigationHttpHandlers.BeginAnalysis(
            req.HttpContext,
            id,
            _investigationService,
            cancellationToken);
    }

    [Function("ResolveInvestigation")]
    public Task<IResult> ResolveInvestigation(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/investigations/{id:guid}/resolve")]
        HttpRequest req,
        Guid id,
        CancellationToken cancellationToken)
    {
        return InvestigationHttpHandlers.ResolveInvestigation(
            req.HttpContext,
            id,
            _investigationService,
            cancellationToken);
    }

    [Function("ReopenInvestigation")]
    public Task<IResult> ReopenInvestigation(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/investigations/{id:guid}/reopen")]
        HttpRequest req,
        Guid id,
        CancellationToken cancellationToken)
    {
        return InvestigationHttpHandlers.ReopenInvestigation(
            req.HttpContext,
            id,
            _investigationService,
            cancellationToken);
    }
}
