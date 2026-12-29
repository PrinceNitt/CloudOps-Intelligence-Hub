using CloudOps.Domain.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CloudOps.Http;

/// <summary>
/// Runs a database-dependent operation and maps database unavailability to 503.
/// Other outcomes are mapped by the caller (201/200/204 and domain 400/404/409).
/// </summary>
public static class DatabaseOperation
{
    public static async Task<IResult> ExecuteAsync(
        HttpContext httpContext,
        Func<Task<Result>> operation,
        Func<Result, IResult> map)
    {
        try
        {
            return map(await operation());
        }
        catch (Exception ex) when (DatabaseUnavailable.Is(ex))
        {
            LogUnavailable(httpContext, ex);
            return DatabaseUnavailable.Result();
        }
    }

    public static async Task<IResult> ExecuteAsync<T>(
        HttpContext httpContext,
        Func<Task<Result<T>>> operation,
        Func<Result<T>, IResult> map)
    {
        try
        {
            return map(await operation());
        }
        catch (Exception ex) when (DatabaseUnavailable.Is(ex))
        {
            LogUnavailable(httpContext, ex);
            return DatabaseUnavailable.Result();
        }
    }

    private static void LogUnavailable(HttpContext httpContext, Exception exception)
    {
        var logger = httpContext.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(DatabaseOperation));

        logger.LogWarning(
            exception,
            "Database unavailable while processing request {CorrelationId} {Method} {Path}",
            CorrelationContext.Get(httpContext),
            httpContext.Request.Method,
            httpContext.Request.Path);
    }
}
