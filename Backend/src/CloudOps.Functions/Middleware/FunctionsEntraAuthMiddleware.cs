using System.Text.Json;
using CloudOps.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.Logging;

namespace CloudOps.Functions.Middleware;

/// <summary>
/// Enforces Microsoft Entra ID Bearer JWT authentication and scope/role authorization
/// on business API routes when EntraId:Enabled is true.
/// Health endpoints (/health/live, /health/ready, /api/health) remain anonymous.
/// </summary>
public sealed class FunctionsEntraAuthMiddleware : IFunctionsWorkerMiddleware
{
    private static readonly string[] AnonymousPaths =
    [
        "/health/live",
        "/health/ready",
        "/api/health"
    ];

    private static readonly string[] ApproverFunctions =
    [
        "ApproveRca"
    ];

    private readonly EntraIdOptions _options;
    private readonly IEntraTokenValidator _tokenValidator;
    private readonly ILogger<FunctionsEntraAuthMiddleware> _logger;

    public FunctionsEntraAuthMiddleware(
        EntraIdOptions options,
        IEntraTokenValidator tokenValidator,
        ILogger<FunctionsEntraAuthMiddleware> logger)
    {
        _options = options;
        _tokenValidator = tokenValidator;
        _logger = logger;
    }

    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        if (!_options.Enabled)
        {
            await next(context);
            return;
        }

        var httpContext = context.GetHttpContext();
        if (httpContext is null)
        {
            if (IsHttpTriggered(context))
            {
                throw new InvalidOperationException(
                    $"HTTP context is unavailable for HTTP function '{context.FunctionDefinition.Name}'; refusing to bypass authentication.");
            }

            await next(context);
            return;
        }

        if (IsAnonymousPath(httpContext.Request.Path))
        {
            await next(context);
            return;
        }

        var token = ExtractBearerToken(httpContext.Request);
        if (string.IsNullOrWhiteSpace(token))
        {
            LogRejected(httpContext, "Unauthorized", "MissingBearerToken");
            await WriteUnauthorizedAsync(
                httpContext,
                "Bearer",
                "A valid Microsoft Entra ID bearer token is required.");
            return;
        }

        var outcome = await _tokenValidator.ValidateAsync(token, httpContext.RequestAborted);
        if (!outcome.IsAuthenticated || outcome.Principal is null)
        {
            LogRejected(httpContext, "Unauthorized", outcome.FailureReason ?? "InvalidToken");
            await WriteUnauthorizedAsync(
                httpContext,
                "Bearer error=\"invalid_token\"",
                "The provided bearer token is invalid or expired.");
            return;
        }

        var requiresApprover = IsApproverFunction(context.FunctionDefinition.Name) &&
            EntraIdOptions.SplitList(_options.ApproverScope).Count > 0;

        if (!EntraJwtTokenValidator.HasRequiredScope(outcome.Principal, _options.RequiredScope) ||
            (requiresApprover && !EntraJwtTokenValidator.HasRequiredScope(outcome.Principal, _options.ApproverScope)))
        {
            LogRejected(httpContext, "Forbidden", requiresApprover ? "InsufficientApproverScope" : "InsufficientScope");
            httpContext.Response.Headers.WWWAuthenticate = "Bearer error=\"insufficient_scope\"";
            await WriteProblemAsync(
                httpContext,
                StatusCodes.Status403Forbidden,
                "https://tools.ietf.org/html/rfc7231#section-6.5.3",
                "Forbidden",
                "Auth.Forbidden",
                "The caller does not have the required scope or role for this operation.");
            return;
        }

        httpContext.User = outcome.Principal;

        if (!HttpMethods.IsGet(httpContext.Request.Method) && !HttpMethods.IsHead(httpContext.Request.Method))
        {
            // Audit trail for state-changing calls: object and application identifiers only.
            _logger.LogInformation(
                "Authorized {Method} {Path} Function={Function} CallerObjectId={CallerObjectId} CallerAppId={CallerAppId} CorrelationId={CorrelationId}",
                httpContext.Request.Method,
                httpContext.Request.Path.Value,
                context.FunctionDefinition.Name,
                outcome.Principal.FindFirst("oid")?.Value,
                outcome.Principal.FindFirst("azp")?.Value ?? outcome.Principal.FindFirst("appid")?.Value,
                CorrelationContext.Get(httpContext));
        }

        await next(context);
    }

    private void LogRejected(HttpContext httpContext, string outcome, string reason)
    {
        _logger.LogWarning(
            "{Outcome} request {Method} {Path} Reason={Reason} CorrelationId={CorrelationId}",
            outcome,
            httpContext.Request.Method,
            httpContext.Request.Path.Value,
            reason,
            CorrelationContext.Get(httpContext));
    }

    private static bool IsHttpTriggered(FunctionContext context) =>
        context.FunctionDefinition.InputBindings.Values.Any(binding =>
            string.Equals(binding.Type, "httpTrigger", StringComparison.OrdinalIgnoreCase));

    private static bool IsApproverFunction(string functionName) =>
        ApproverFunctions.Contains(functionName, StringComparer.Ordinal);

    private static bool IsAnonymousPath(PathString path)
    {
        var value = path.Value;
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        foreach (var anonymous in AnonymousPaths)
        {
            if (string.Equals(value, anonymous, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string? ExtractBearerToken(HttpRequest request)
    {
        if (!request.Headers.TryGetValue("Authorization", out var values) || values.Count != 1)
        {
            return null;
        }

        var header = values.ToString();
        const string prefix = "Bearer ";
        if (!header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = header[prefix.Length..].Trim();
        return string.IsNullOrWhiteSpace(token) ? null : token;
    }

    private static Task WriteUnauthorizedAsync(HttpContext context, string challenge, string detail)
    {
        context.Response.Headers.WWWAuthenticate = challenge;
        return WriteProblemAsync(
            context,
            StatusCodes.Status401Unauthorized,
            "https://tools.ietf.org/html/rfc7235#section-3.1",
            "Unauthorized",
            "Auth.Unauthorized",
            detail);
    }

    private static async Task WriteProblemAsync(
        HttpContext context,
        int statusCode,
        string type,
        string title,
        string code,
        string detail)
    {
        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = statusCode;

        var problem = new
        {
            type,
            title,
            status = statusCode,
            detail,
            code,
            traceId = CorrelationContext.Get(context)
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
