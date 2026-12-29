using Microsoft.AspNetCore.Http;

namespace CloudOps.Http;

/// <summary>
/// Correlation identifier shared by Functions middleware, HTTP handlers, and ProblemDetails.
/// </summary>
public static class CorrelationContext
{
    public const string HeaderName = "X-Correlation-ID";
    public const string ItemKey = "CloudOps.CorrelationId";
    public const int MaxLength = 128;

    public static string Resolve(HttpContext httpContext)
    {
        if (httpContext.Request.Headers.TryGetValue(HeaderName, out var incoming))
        {
            var candidate = incoming.ToString().Trim();
            if (IsValid(candidate))
            {
                return candidate;
            }
        }

        return httpContext.TraceIdentifier;
    }

    public static string Get(HttpContext httpContext)
    {
        if (httpContext.Items.TryGetValue(ItemKey, out var value) &&
            value is string correlationId &&
            !string.IsNullOrWhiteSpace(correlationId))
        {
            return correlationId;
        }

        return httpContext.TraceIdentifier;
    }

    public static void Set(HttpContext httpContext, string correlationId)
    {
        httpContext.Items[ItemKey] = correlationId;
        httpContext.TraceIdentifier = correlationId;
    }

    public static bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaxLength)
        {
            return false;
        }

        foreach (var ch in value)
        {
            if (char.IsControl(ch))
            {
                return false;
            }
        }

        return true;
    }
}
