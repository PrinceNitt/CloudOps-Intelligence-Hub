using System.Diagnostics;
using CloudOps.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.Logging;

namespace CloudOps.Functions.Middleware;

/// <summary>
/// Assigns a correlation identifier to every HTTP request, echoes it on the
/// response with baseline security headers, and writes a completion log with method, path, status, and duration.
/// Request bodies, connection strings, and tokens are never logged.
/// </summary>
public sealed class FunctionsCorrelationMiddleware : IFunctionsWorkerMiddleware
{
    private readonly ILogger<FunctionsCorrelationMiddleware> _logger;

    public FunctionsCorrelationMiddleware(ILogger<FunctionsCorrelationMiddleware> logger)
    {
        _logger = logger;
    }

    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        var httpContext = context.GetHttpContext();
        if (httpContext is null)
        {
            await next(context);
            return;
        }

        var correlationId = CorrelationContext.Resolve(httpContext);
        CorrelationContext.Set(httpContext, correlationId);
        context.Items[CorrelationContext.ItemKey] = correlationId;

        httpContext.Response.OnStarting(() =>
        {
            var headers = httpContext.Response.Headers;
            headers[CorrelationContext.HeaderName] = correlationId;
            headers.XContentTypeOptions = "nosniff";
            if (!headers.ContainsKey("Cache-Control"))
            {
                headers.CacheControl = "no-store";
            }

            return Task.CompletedTask;
        });

        var started = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            var elapsedMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            _logger.LogInformation(
                "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs} ms CorrelationId={CorrelationId}",
                httpContext.Request.Method,
                httpContext.Request.Path.Value,
                httpContext.Response.StatusCode,
                elapsedMs,
                correlationId);
        }
    }
}
