using System.Net;
using System.Text;
using System.Text.Json;
using CloudOps.Application.Dtos;

namespace CloudOps.Tests.Functions;

/// <summary>
/// Investigation HTTP contract tests against the real Functions host.
/// Each test starts an isolated in-memory Functions process so list
/// assertions match the existing API factory behavior.
/// </summary>
public class InvestigationFunctionsHttpTests
{
    [Fact]
    public async Task CreateInvestigation_ValidRequest_Returns201AndCreatedInvestigation()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await PostJsonAsync(host.Client, "/api/investigations", new { Title = "Investigate outage", RelatedIncidentId = (Guid?)null });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadAsDtoAsync<InvestigationDto>(response);
        Assert.Equal("Investigate outage", body.Title);
        Assert.Equal("New", body.Status);
        Assert.NotEqual(Guid.Empty, body.Id);
        Assert.Null(body.ResolvedAt);
        Assert.Equal($"/api/investigations/{body.Id}", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task CreateInvestigation_EmptyTitle_Returns400ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await PostJsonAsync(host.Client, "/api/investigations", new { Title = string.Empty, RelatedIncidentId = (Guid?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal(400, problem.Status);
        Assert.Equal("Validation error", problem.Title);
        Assert.Equal("Investigation.TitleRequired", problem.Code);
    }

    [Fact]
    public async Task CreateInvestigation_TitleTooLong_Returns400ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await PostJsonAsync(host.Client, "/api/investigations", new { Title = new string('a', 201), RelatedIncidentId = (Guid?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal("Investigation.TitleTooLong", problem.Code);
    }

    [Fact]
    public async Task CreateInvestigation_UnknownRelatedIncident_Returns404ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await PostJsonAsync(host.Client, "/api/investigations", new { Title = "Related Investigation", RelatedIncidentId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal(404, problem.Status);
        Assert.Equal("Investigation.RelatedIncidentNotFound", problem.Code);
    }

    [Fact]
    public async Task CreateInvestigation_EmptyRelatedIncidentId_Returns400ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await PostJsonAsync(host.Client, "/api/investigations", new { Title = "Related Investigation", RelatedIncidentId = Guid.Empty });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal(400, problem.Status);
        Assert.Equal("Validation.Error", problem.Code);
    }

    [Fact]
    public async Task CreateInvestigation_WithExistingRelatedIncident_Returns201AndRelatedIncidentId()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var incident = await CreateIncidentAsync(host.Client, "Related Incident", "High");

        var response = await PostJsonAsync(host.Client, "/api/investigations", new { Title = "Related Investigation", RelatedIncidentId = incident.Id });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadAsDtoAsync<InvestigationDto>(response);
        Assert.Equal("Related Investigation", body.Title);
        Assert.Equal(incident.Id, body.RelatedIncidentId);
    }

    [Fact]
    public async Task GetInvestigationById_Existing_Returns200AndDto()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var created = await CreateInvestigationAsync(host.Client, "Existing Investigation");

        var response = await host.Client.GetAsync($"/api/investigations/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsDtoAsync<InvestigationDto>(response);
        Assert.Equal(created.Id, body.Id);
        Assert.Equal("Existing Investigation", body.Title);
    }

    [Fact]
    public async Task GetInvestigationById_NotFound_Returns404ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await host.Client.GetAsync($"/api/investigations/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal(404, problem.Status);
        Assert.Equal("Investigation.NotFound", problem.Code);
    }

    [Fact]
    public async Task GetInvestigations_ReturnsPagedResults()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        await CreateInvestigationAsync(host.Client, "Page Item 1");
        await CreateInvestigationAsync(host.Client, "Page Item 2");

        var response = await host.Client.GetAsync("/api/investigations?pageNumber=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsDtoAsync<PagedResultDto<InvestigationDto>>(response);
        Assert.Equal(2, body.TotalCount);
        Assert.Equal(2, body.Items.Count);
    }

    [Fact]
    public async Task GetInvestigations_WithStatusFilter_ReturnsMatchingItems()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        await CreateInvestigationAsync(host.Client, "New Investigation");
        var started = await CreateInvestigationAsync(host.Client, "To Start");
        await StartInvestigationAsync(host.Client, started.Id);

        var response = await host.Client.GetAsync("/api/investigations?status=Collecting&pageNumber=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsDtoAsync<PagedResultDto<InvestigationDto>>(response);
        Assert.Equal(1, body.TotalCount);
        Assert.Single(body.Items);
        Assert.Equal("Collecting", body.Items[0].Status);
    }

    [Fact]
    public async Task GetInvestigations_WithInvalidStatusFilter_Returns400ProblemDetails()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await host.Client.GetAsync("/api/investigations?status=InvalidValue&pageNumber=1&pageSize=10");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal("Validation.Error", problem.Code);
    }

    [Fact]
    public async Task GetInvestigations_PageNumberLessThanOne_Returns400()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await host.Client.GetAsync("/api/investigations?pageNumber=0&pageSize=10");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetInvestigations_PageSizeLessThanOne_Returns400()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await host.Client.GetAsync("/api/investigations?pageNumber=1&pageSize=0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetInvestigations_PageSizeGreaterThan100_Returns400()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var response = await host.Client.GetAsync("/api/investigations?pageNumber=1&pageSize=101");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StartInvestigation_NewInvestigation_Returns204()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var investigation = await CreateInvestigationAsync(host.Client, "To Start");

        var response = await host.Client.PostAsync($"/api/investigations/{investigation.Id}/start", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task StartInvestigation_AlreadyCollecting_Returns409()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var investigation = await CreateInvestigationAsync(host.Client, "Already Collecting");
        await StartInvestigationAsync(host.Client, investigation.Id);

        var response = await host.Client.PostAsync($"/api/investigations/{investigation.Id}/start", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal(409, problem.Status);
        Assert.Equal("Investigation.AlreadyStarted", problem.Code);
    }

    [Fact]
    public async Task BeginAnalysis_CollectingInvestigation_Returns204()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var investigation = await CreateInvestigationAsync(host.Client, "To Analyze");
        await StartInvestigationAsync(host.Client, investigation.Id);

        var response = await host.Client.PostAsync($"/api/investigations/{investigation.Id}/analyze", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task BeginAnalysis_FromNewState_Returns409()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var investigation = await CreateInvestigationAsync(host.Client, "Not Started");

        var response = await host.Client.PostAsync($"/api/investigations/{investigation.Id}/analyze", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal("Investigation.NotCollecting", problem.Code);
    }

    [Fact]
    public async Task ResolveInvestigation_AnalyzingInvestigation_Returns204()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var investigation = await CreateInvestigationAsync(host.Client, "To Resolve");
        await StartInvestigationAsync(host.Client, investigation.Id);
        await BeginAnalysisAsync(host.Client, investigation.Id);

        var response = await host.Client.PostAsync($"/api/investigations/{investigation.Id}/resolve", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task ResolveInvestigation_FromNewState_Returns409()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var investigation = await CreateInvestigationAsync(host.Client, "Not Started");

        var response = await host.Client.PostAsync($"/api/investigations/{investigation.Id}/resolve", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task ReopenInvestigation_ResolvedInvestigation_Returns204()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var investigation = await CreateInvestigationAsync(host.Client, "To Reopen");
        await StartInvestigationAsync(host.Client, investigation.Id);
        await BeginAnalysisAsync(host.Client, investigation.Id);
        await ResolveInvestigationAsync(host.Client, investigation.Id);

        var response = await host.Client.PostAsync($"/api/investigations/{investigation.Id}/reopen", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task ReopenInvestigation_NotResolved_Returns409()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var investigation = await CreateInvestigationAsync(host.Client, "Not Resolved");
        await StartInvestigationAsync(host.Client, investigation.Id);

        var response = await host.Client.PostAsync($"/api/investigations/{investigation.Id}/reopen", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await ReadAsProblemDetailsAsync(response);
        Assert.Equal("Investigation.NotResolved", problem.Code);
    }

    [Fact]
    public async Task InvestigationLifecycle_NotFound_Returns404()
    {
        await using var host = await FunctionsHttpHost.StartAsync(useInMemory: true);
        var missing = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await host.Client.PostAsync($"/api/investigations/{missing}/start", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await host.Client.PostAsync($"/api/investigations/{missing}/analyze", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await host.Client.PostAsync($"/api/investigations/{missing}/resolve", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await host.Client.PostAsync($"/api/investigations/{missing}/reopen", null)).StatusCode);
    }

    private static async Task<IncidentDto> CreateIncidentAsync(HttpClient client, string title, string severity)
    {
        var response = await PostJsonAsync(client, "/api/incidents", new { Title = title, Severity = severity });
        response.EnsureSuccessStatusCode();
        return await ReadAsDtoAsync<IncidentDto>(response);
    }

    private static async Task<InvestigationDto> CreateInvestigationAsync(HttpClient client, string title)
    {
        var response = await PostJsonAsync(client, "/api/investigations", new { Title = title, RelatedIncidentId = (Guid?)null });
        response.EnsureSuccessStatusCode();
        return await ReadAsDtoAsync<InvestigationDto>(response);
    }

    private static async Task StartInvestigationAsync(HttpClient client, Guid id)
    {
        var response = await client.PostAsync($"/api/investigations/{id}/start", null);
        response.EnsureSuccessStatusCode();
    }

    private static async Task BeginAnalysisAsync(HttpClient client, Guid id)
    {
        var response = await client.PostAsync($"/api/investigations/{id}/analyze", null);
        response.EnsureSuccessStatusCode();
    }

    private static async Task ResolveInvestigationAsync(HttpClient client, Guid id)
    {
        var response = await client.PostAsync($"/api/investigations/{id}/resolve", null);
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
