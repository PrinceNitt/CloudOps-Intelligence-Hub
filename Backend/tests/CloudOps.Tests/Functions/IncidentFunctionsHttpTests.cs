using System.Net;
using System.Text;
using System.Text.Json;
using CloudOps.Application.Dtos;

namespace CloudOps.Tests.Functions;

/// <summary>
/// Incident HTTP contract tests against the real Functions host.
/// Each test starts an isolated in-memory Functions process so list
/// assertions match the existing API factory behavior.
/// </summary>
public class IncidentFunctionsHttpTests
{
    [Fact]
    public async Task ReportIncident_ValidRequest_Returns201AndCreatedIncident()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await PostJsonAsync(host.Client, "/api/incidents", new { Title = "Production outage", Severity = "High" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadAsDtoAsync<IncidentDto>(response);
        Assert.Equal("Production outage", body.Title);
        Assert.Equal("High", body.Severity);
        Assert.Equal("Open", body.Status);
        Assert.NotEqual(Guid.Empty, body.Id);
        Assert.Null(body.ResolvedAt);
        Assert.Equal($"/api/incidents/{body.Id}", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task ReportIncident_EmptyTitle_Returns400ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await PostJsonAsync(host.Client, "/api/incidents", new { Title = string.Empty, Severity = "High" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal(400, problem.Status);
        Assert.Equal("Validation error", problem.Title);
        Assert.Equal("Incident.TitleRequired", problem.Code);
    }

    [Fact]
    public async Task ReportIncident_EmptySeverity_Returns400ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await PostJsonAsync(host.Client, "/api/incidents", new { Title = "Test", Severity = string.Empty });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal(400, problem.Status);
        Assert.Equal("Incident.SeverityRequired", problem.Code);
    }

    [Fact]
    public async Task ReportIncident_InvalidSeverity_Returns400ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await PostJsonAsync(host.Client, "/api/incidents", new { Title = "Test", Severity = "Foo" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal("Incident.SeverityInvalid", problem.Code);
    }

    [Fact]
    public async Task ReportIncident_TitleTooLong_Returns400ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await PostJsonAsync(host.Client, "/api/incidents", new { Title = new string('a', 201), Severity = "High" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal("Incident.TitleTooLong", problem.Code);
    }

    [Fact]
    public async Task GetIncidentById_Existing_Returns200AndDto()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var created = await CreateIncidentAsync(host.Client, "Existing Incident", "Medium");

        var response = await host.Client.GetAsync($"/api/incidents/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsDtoAsync<IncidentDto>(response);
        Assert.Equal(created.Id, body.Id);
        Assert.Equal("Existing Incident", body.Title);
    }

    [Fact]
    public async Task GetIncidentById_NotFound_Returns404ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await host.Client.GetAsync($"/api/incidents/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal(404, problem.Status);
        Assert.Equal("Incident.NotFound", problem.Code);
    }

    [Fact]
    public async Task GetIncidents_ReturnsPagedResults()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        await CreateIncidentAsync(host.Client, "Page Item 1", "High");
        await CreateIncidentAsync(host.Client, "Page Item 2", "Medium");

        var response = await host.Client.GetAsync("/api/incidents?pageNumber=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsDtoAsync<PagedResultDto<IncidentDto>>(response);
        Assert.Equal(2, body.TotalCount);
        Assert.Equal(2, body.Items.Count);
    }

    [Fact]
    public async Task GetIncidents_WithStatusFilter_ReturnsMatchingItems()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        await CreateIncidentAsync(host.Client, "Open Incident", "High");
        var mitigated = await CreateIncidentAsync(host.Client, "To Mitigate", "High");
        await MitigateIncidentAsync(host.Client, mitigated.Id);

        var response = await host.Client.GetAsync("/api/incidents?status=Mitigated&pageNumber=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsDtoAsync<PagedResultDto<IncidentDto>>(response);
        Assert.Equal(1, body.TotalCount);
        Assert.Single(body.Items);
        Assert.Equal("Mitigated", body.Items[0].Status);
    }

    [Fact]
    public async Task GetIncidents_WithInvalidStatusFilter_Returns400ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await host.Client.GetAsync("/api/incidents?status=InvalidValue&pageNumber=1&pageSize=10");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal("Validation.Error", problem.Code);
    }

    [Fact]
    public async Task GetIncidents_PageNumberLessThanOne_Returns400()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await host.Client.GetAsync("/api/incidents?pageNumber=0&pageSize=10");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetIncidents_PageSizeLessThanOne_Returns400()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await host.Client.GetAsync("/api/incidents?pageNumber=1&pageSize=0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetIncidents_PageSizeGreaterThan100_Returns400()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await host.Client.GetAsync("/api/incidents?pageNumber=1&pageSize=101");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task MitigateIncident_OpenIncident_Returns204()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var incident = await CreateIncidentAsync(host.Client, "To Mitigate", "High");

        var response = await host.Client.PostAsync($"/api/incidents/{incident.Id}/mitigate", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task MitigateIncident_AlreadyMitigated_Returns409()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var incident = await CreateIncidentAsync(host.Client, "Already Mitigated", "High");
        await MitigateIncidentAsync(host.Client, incident.Id);

        var response = await host.Client.PostAsync($"/api/incidents/{incident.Id}/mitigate", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal(409, problem.Status);
        Assert.Equal("Incident.AlreadyMitigated", problem.Code);
    }

    [Fact]
    public async Task ResolveIncident_MitigatedIncident_Returns204()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var incident = await CreateIncidentAsync(host.Client, "To Resolve", "High");
        await MitigateIncidentAsync(host.Client, incident.Id);

        var response = await host.Client.PostAsync($"/api/incidents/{incident.Id}/resolve", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task ResolveIncident_NotMitigated_Returns409()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var incident = await CreateIncidentAsync(host.Client, "Not Mitigated", "High");

        var response = await host.Client.PostAsync($"/api/incidents/{incident.Id}/resolve", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task ReopenIncident_ResolvedIncident_Returns204()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var incident = await CreateIncidentAsync(host.Client, "To Reopen", "High");
        await MitigateIncidentAsync(host.Client, incident.Id);
        await ResolveIncidentAsync(host.Client, incident.Id);

        var response = await host.Client.PostAsync($"/api/incidents/{incident.Id}/reopen", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task ReopenIncident_NotResolved_Returns409()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var incident = await CreateIncidentAsync(host.Client, "Not Resolved", "High");
        await MitigateIncidentAsync(host.Client, incident.Id);

        var response = await host.Client.PostAsync($"/api/incidents/{incident.Id}/reopen", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task IncidentLifecycle_NotFound_Returns404()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var missing = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await host.Client.PostAsync($"/api/incidents/{missing}/mitigate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await host.Client.PostAsync($"/api/incidents/{missing}/resolve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await host.Client.PostAsync($"/api/incidents/{missing}/reopen", null)).StatusCode);
    }

    private static async Task<IncidentDto> CreateIncidentAsync(HttpClient client, string title, string severity)
    {
        var response = await PostJsonAsync(client, "/api/incidents", new { Title = title, Severity = severity });
        response.EnsureSuccessStatusCode();
        return await ReadAsDtoAsync<IncidentDto>(response);
    }

    private static async Task MitigateIncidentAsync(HttpClient client, Guid id)
    {
        var response = await client.PostAsync($"/api/incidents/{id}/mitigate", null);
        response.EnsureSuccessStatusCode();
    }

    private static async Task ResolveIncidentAsync(HttpClient client, Guid id)
    {
        var response = await client.PostAsync($"/api/incidents/{id}/resolve", null);
        response.EnsureSuccessStatusCode();
    }

    private static Task<HttpResponseMessage> PostJsonAsync(HttpClient client, string path, object request)
    {
        var content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
        return client.PostAsync(path, content);
    }

    private static async Task<T> ReadAsDtoAsync<T>(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }

    private static async Task<ProblemDetailsDto> ReadAsProblemDetailsAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<ProblemDetailsDto>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }

    private sealed class ProblemDetailsDto
    {
        public int? Status { get; set; }
        public string? Title { get; set; }
        public string? Code { get; set; }
    }

    private sealed class PagedResultDto<T>
    {
        public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
        public int TotalCount { get; set; }
    }
}
