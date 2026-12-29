using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace CloudOps.Http;

/// <summary>
/// Global exception handling middleware.
///
/// Catches unhandled exceptions, logs them with structured logging,
/// and returns a sanitized error response (no stack traces or internal
/// details leaked to the client).
///
/// Database unavailability is mapped to 503 Service Unavailable with ProblemDetails
/// so clients can retry when the database is down; every other exception is still
/// returned as a sanitized 500.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex) when (DatabaseUnavailable.Is(ex))
        {
            _logger.LogWarning(ex, "Database unavailable while processing request {RequestId} {Method} {Path}",
                context.TraceIdentifier, context.Request.Method, context.Request.Path);

            await DatabaseUnavailable.Result().ExecuteAsync(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception occurred while processing request {RequestId} {Method} {Path}",
                context.TraceIdentifier, context.Request.Method, context.Request.Path);

            await WriteSanitized500Async(context);
        }
    }

    public static async Task WriteSanitized500Async(HttpContext context)
    {
        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var problem = new
        {
            type = "https://tools.ietf.org/html/rfc7231#section-6.6.1",
            title = "An unexpected error occurred",
            status = StatusCodes.Status500InternalServerError,
            traceId = CorrelationContext.Get(context)
        };

        var json = JsonSerializer.Serialize(problem);
        await context.Response.WriteAsync(json);
    }
}
