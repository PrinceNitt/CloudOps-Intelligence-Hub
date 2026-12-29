using System.Net;
using System.Text;
using System.Text.Json;

namespace CloudOps.Tests.Functions;

public class IncidentFunctionsNoSqlHttpTests
{
    [Fact]
    public async Task ReportIncident_WithoutSql_Returns503DatabaseUnavailable()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: false);
        var content = new StringContent(
            JsonSerializer.Serialize(new { Title = "Payment API returning HTTP 500", Severity = "High" }),
            Encoding.UTF8,
            "application/json");

        var response = await host.Client.PostAsync("/api/incidents", content);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        Assert.Equal(503, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Database.Unavailable", document.RootElement.GetProperty("code").GetString());
        Assert.Equal("https://api.cloudops.example/problems/database-unavailable", document.RootElement.GetProperty("type").GetString());
    }

    [Fact]
    public async Task GetIncidentById_WithoutSql_Returns503DatabaseUnavailable()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: false);
        var response = await host.Client.GetAsync($"/api/incidents/{Guid.NewGuid()}");

        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        Assert.Equal(503, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Database.Unavailable", document.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task HealthEndpoints_WithoutSql_PreserveLiveAndReadyContract()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: false);

        var live = await host.Client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal("Healthy", await live.Content.ReadAsStringAsync());

        var ready = await host.Client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal("Unhealthy", await ready.Content.ReadAsStringAsync());
    }
}
