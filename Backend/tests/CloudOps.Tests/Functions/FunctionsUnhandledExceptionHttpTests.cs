using System.Net;
using System.Text.Json;

namespace CloudOps.Tests.Functions;

/// <summary>
/// Verifies the Functions host returns the sanitized unhandled 500 contract.
/// </summary>
public class FunctionsUnhandledExceptionHttpTests
{
    [Fact]
    public async Task UnhandledException_ReturnsSanitized500ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(
            useInMemory: true,
            forceUnhandledException: true);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("X-CloudOps-Test-Unhandled", "1");
        request.Headers.Add("X-Correlation-ID", "unhandled-correlation-500");

        var response = await host.Client.SendAsync(request);
        var json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.TryGetValues("X-Correlation-ID", out var correlationValues));
        Assert.Equal("unhandled-correlation-500", Assert.Single(correlationValues));

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal("https://tools.ietf.org/html/rfc7231#section-6.6.1", root.GetProperty("type").GetString());
        Assert.Equal("An unexpected error occurred", root.GetProperty("title").GetString());
        Assert.Equal(500, root.GetProperty("status").GetInt32());
        Assert.Equal("unhandled-correlation-500", root.GetProperty("traceId").GetString());
        Assert.False(root.TryGetProperty("code", out _));
        Assert.DoesNotContain("Forced unhandled exception", json, StringComparison.Ordinal);
        Assert.DoesNotContain("stack", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("InvalidOperationException", json, StringComparison.Ordinal);
    }
}
