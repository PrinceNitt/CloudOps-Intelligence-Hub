using System.Net;
using System.Text;
using System.Text.Json;

namespace CloudOps.Tests.Functions;

/// <summary>
/// Request-body validation for Functions create endpoints.
/// Missing or invalid JSON must return the shared Validation.Error contract.
/// </summary>
public class FunctionsRequestBodyValidationHttpTests
{
    [Fact]
    public async Task ReportIncident_MissingBody_Returns400ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);

        var response = await host.Client.PostAsync("/api/incidents", content: null);

        await AssertRequestBodyRequiredAsync(response);
    }

    [Fact]
    public async Task ReportIncident_InvalidJson_Returns400ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var content = new StringContent("{", Encoding.UTF8, "application/json");

        var response = await host.Client.PostAsync("/api/incidents", content);

        await AssertRequestBodyRequiredAsync(response);
    }

    [Fact]
    public async Task CreateInvestigation_MissingBody_Returns400ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);

        var response = await host.Client.PostAsync("/api/investigations", content: null);

        await AssertRequestBodyRequiredAsync(response);
    }

    [Fact]
    public async Task CreateInvestigation_InvalidJson_Returns400ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var content = new StringContent("{", Encoding.UTF8, "application/json");

        var response = await host.Client.PostAsync("/api/investigations", content);

        await AssertRequestBodyRequiredAsync(response);
    }

    private static async Task AssertRequestBodyRequiredAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal(400, root.GetProperty("status").GetInt32());
        Assert.Equal("Validation error", root.GetProperty("title").GetString());
        Assert.Equal("Request body is required.", root.GetProperty("detail").GetString());
        Assert.Equal("Validation.Error", root.GetProperty("code").GetString());
        Assert.Equal("https://api.cloudops.example/problems/validation", root.GetProperty("type").GetString());
    }
}
