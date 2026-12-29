using CloudOps.Application.Dtos;
using CloudOps.Application.Interfaces;
using CloudOps.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;

namespace CloudOps.Functions.Functions;

/// <summary>
/// Incident HTTP triggers for the Functions business API host.
/// Handlers are shared through <see cref="IncidentHttpHandlers"/>.
/// Application services are constructor-injected; isolated-worker method
/// parameters are reserved for trigger and binding values.
/// </summary>
public class IncidentFunctions
{
    private readonly IIncidentService _incidentService;

    public IncidentFunctions(IIncidentService incidentService)
    {
        _incidentService = incidentService;
    }

    [Function("ReportIncident")]
    public async Task<IResult> ReportIncident(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/incidents")]
        HttpRequest req,
        CancellationToken cancellationToken)
    {
        var request = await HttpRequestParsing.ReadJsonAsync<ReportIncidentRequest>(req, cancellationToken);
        if (request is null)
        {
            return ApiResults.ValidationProblem("Validation error", "Request body is required.");
        }

        return await IncidentHttpHandlers.ReportIncident(
            req.HttpContext,
            request,
            _incidentService,
            cancellationToken);
    }

    [Function("GetIncidentById")]
    public Task<IResult> GetIncidentById(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/incidents/{id:guid}")]
        HttpRequest req,
        Guid id,
        CancellationToken cancellationToken)
    {
        return IncidentHttpHandlers.GetIncidentById(
            req.HttpContext,
            id,
            _incidentService,
            cancellationToken);
    }

    [Function("GetIncidentsPaged")]
    public Task<IResult> GetIncidentsPaged(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/incidents")]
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

        return IncidentHttpHandlers.GetIncidentsPaged(
            req.HttpContext,
            status,
            pageNumber,
            pageSize,
            _incidentService,
            cancellationToken);
    }

    [Function("MitigateIncident")]
    public Task<IResult> MitigateIncident(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/incidents/{id:guid}/mitigate")]
        HttpRequest req,
        Guid id,
        CancellationToken cancellationToken)
    {
        return IncidentHttpHandlers.MitigateIncident(
            req.HttpContext,
            id,
            _incidentService,
            cancellationToken);
    }

    [Function("ResolveIncident")]
    public Task<IResult> ResolveIncident(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/incidents/{id:guid}/resolve")]
        HttpRequest req,
        Guid id,
        CancellationToken cancellationToken)
    {
        return IncidentHttpHandlers.ResolveIncident(
            req.HttpContext,
            id,
            _incidentService,
            cancellationToken);
    }

    [Function("ReopenIncident")]
    public Task<IResult> ReopenIncident(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "api/incidents/{id:guid}/reopen")]
        HttpRequest req,
        Guid id,
        CancellationToken cancellationToken)
    {
        return IncidentHttpHandlers.ReopenIncident(
            req.HttpContext,
            id,
            _incidentService,
            cancellationToken);
    }
}
