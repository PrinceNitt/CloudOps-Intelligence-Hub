using CloudOps.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;

namespace CloudOps.Functions.Functions;

/// <summary>
/// HTTP health endpoints for the Functions host.
///
/// GET /api/health     Existing Functions smoke endpoint.
/// GET /health/live    Liveness. Does not depend on SQL Server.
/// GET /health/ready   Readiness. Uses the existing SQL Server health check.
///
/// ASP.NET Core integration does not expose MapHealthChecks, so these
/// triggers invoke HealthCheckService and return Healthy/Unhealthy text responses.
/// </summary>
public class HealthFunction
{
    private readonly ILogger<HealthFunction> _logger;
    private readonly ICloudOpsService _cloudOpsService;
    private readonly HealthCheckService _healthChecks;

    public HealthFunction(
        ILogger<HealthFunction> logger,
        ICloudOpsService cloudOpsService,
        HealthCheckService healthChecks)
    {
        _logger = logger;
        _cloudOpsService = cloudOpsService;
        _healthChecks = healthChecks;
    }

    [Function("Health")]
    public IActionResult Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "api/health")]
        HttpRequest req)
    {
        _logger.LogInformation("Health check requested at {Time}.", DateTimeOffset.UtcNow);

        return new OkObjectResult(new
        {
            status = "healthy",
            service = _cloudOpsService.GetServiceName(),
            timestamp = DateTimeOffset.UtcNow
        });
    }

    [Function("HealthLive")]
    public async Task<IActionResult> Live(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "health/live")]
        HttpRequest req)
    {
        var report = await _healthChecks.CheckHealthAsync(
            registration => registration.Tags.Count == 0 ||
                !registration.Tags.Contains("ready"));

        return ToHealthResult(report);
    }

    [Function("HealthReady")]
    public async Task<IActionResult> Ready(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "health/ready")]
        HttpRequest req)
    {
        var report = await _healthChecks.CheckHealthAsync(
            registration => registration.Tags.Contains("ready"));

        return ToHealthResult(report);
    }

    private static ContentResult ToHealthResult(HealthReport report)
    {
        // Match the default ASP.NET Core health-check middleware contract:
        // 200 Healthy / 503 Unhealthy with a plain-text body.
        var statusCode = report.Status == HealthStatus.Unhealthy
            ? StatusCodes.Status503ServiceUnavailable
            : StatusCodes.Status200OK;

        return new ContentResult
        {
            StatusCode = statusCode,
            Content = report.Status.ToString(),
            ContentType = "text/plain"
        };
    }
}
