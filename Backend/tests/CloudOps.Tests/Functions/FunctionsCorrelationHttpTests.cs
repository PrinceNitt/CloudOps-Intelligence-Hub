using System.Net;

namespace CloudOps.Tests.Functions;

/// <summary>
/// Verifies the Functions host generates and echoes X-Correlation-ID.
/// </summary>
public class FunctionsCorrelationHttpTests
{
    [Fact]
    public async Task HealthLive_WithoutIncomingHeader_ReturnsGeneratedCorrelationId()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);

        var response = await host.Client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("X-Correlation-ID", out var values));
        var correlationId = Assert.Single(values);
        Assert.False(string.IsNullOrWhiteSpace(correlationId));
    }

    [Fact]
    public async Task HealthLive_WithIncomingHeader_EchoesCorrelationId()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("X-Correlation-ID", "client-correlation-123");

        var response = await host.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("X-Correlation-ID", out var values));
        Assert.Equal("client-correlation-123", Assert.Single(values));
    }
}
