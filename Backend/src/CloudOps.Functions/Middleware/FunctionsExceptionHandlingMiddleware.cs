using CloudOps.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CloudOps.Functions.Middleware;

/// <summary>
/// Functions worker middleware that preserves the API ProblemDetails contract
/// for database unavailability and unexpected failures.
/// </summary>
public sealed class FunctionsExceptionHandlingMiddleware : IFunctionsWorkerMiddleware
{
    private readonly ILogger<FunctionsExceptionHandlingMiddleware> _logger;
    private readonly bool _testHooksAllowed;

    public FunctionsExceptionHandlingMiddleware(
        ILogger<FunctionsExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _logger = logger;
        _testHooksAllowed = environment.IsDevelopment();
    }

    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        try
        {
            ThrowIfTestUnhandled(context);
            await next(context);
        }
        catch (Exception ex)
        {
            var httpContext = context.GetHttpContext();
            if (httpContext is null)
            {
                throw;
            }

            if (DatabaseUnavailable.Is(ex))
            {
                _logger.LogWarning(ex, "Database unavailable while processing request {CorrelationId} {Method} {Path}",
                    CorrelationContext.Get(httpContext), httpContext.Request.Method, httpContext.Request.Path);

                await DatabaseUnavailable.Result().ExecuteAsync(httpContext);
                return;
            }

            _logger.LogError(ex, "Unhandled exception occurred while processing request {CorrelationId} {Method} {Path}",
                CorrelationContext.Get(httpContext), httpContext.Request.Method, httpContext.Request.Path);

            await ExceptionHandlingMiddleware.WriteSanitized500Async(httpContext);
        }
    }

    /// <summary>
    /// HTTP integration tests set CLOUDOPS_TEST_UNHANDLED so a request with
    /// X-CloudOps-Test-Unhandled can exercise the sanitized 500 contract.
    /// The hook is ignored outside the Development environment.
    /// </summary>
    private void ThrowIfTestUnhandled(FunctionContext context)
    {
        if (!_testHooksAllowed || !string.Equals(
                Environment.GetEnvironmentVariable("CLOUDOPS_TEST_UNHANDLED"),
                "true",
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var httpContext = context.GetHttpContext();
        if (httpContext is null)
        {
            return;
        }

        if (httpContext.Request.Headers.ContainsKey("X-CloudOps-Test-Unhandled"))
        {
            throw new InvalidOperationException("Forced unhandled exception for tests.");
        }
    }
}
