using System.Net;
using System.Text;
using System.Text.Json;

namespace CloudOps.Tests.Functions;

public class InvestigationFunctionsNoSqlHttpTests
{
    [Fact]
    public async Task CreateInvestigation_WithoutSql_Returns503DatabaseUnavailable()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: false);
        var content = new StringContent(
            JsonSerializer.Serialize(new { Title = "Investigate payment API failures", RelatedIncidentId = (Guid?)null }),
            Encoding.UTF8,
            "application/json");

        var response = await host.Client.PostAsync("/api/investigations", content);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        Assert.Equal(503, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Database.Unavailable", document.RootElement.GetProperty("code").GetString());
        Assert.Equal("https://api.cloudops.example/problems/database-unavailable", document.RootElement.GetProperty("type").GetString());
    }

    [Fact]
    public async Task GetInvestigationById_WithoutSql_Returns503DatabaseUnavailable()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: false);
        var response = await host.Client.GetAsync($"/api/investigations/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        Assert.Equal(503, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Database.Unavailable", document.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task GetInvestigations_WithoutSql_Returns503DatabaseUnavailable()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: false);
        var response = await host.Client.GetAsync("/api/investigations?pageNumber=1&pageSize=10");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        Assert.Equal(503, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Database.Unavailable", document.RootElement.GetProperty("code").GetString());
    }
}
