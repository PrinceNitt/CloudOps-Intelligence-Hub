extern alias FunctionsHost;

using CloudOps.Application;
using CloudOps.Application.Interfaces;
using CloudOps.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using HealthFunction = FunctionsHost::CloudOps.Functions.Functions.HealthFunction;

namespace CloudOps.Tests.Functions;

/// <summary>
/// Exercises the Functions health triggers with the same Application and
/// Infrastructure registrations used by the Functions host. SQL Server is
/// intentionally unconfigured so readiness must report Unhealthy.
/// </summary>
public class FunctionsHealthTests : IDisposable
{
    private readonly ServiceProvider _services;
    private readonly HealthFunction _healthFunction;

    public FunctionsHealthTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:ConnectionString"] = string.Empty,
                ["ConnectionStrings:CloudOpsDb"] = string.Empty
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddApplicationServices();
        services.AddInfrastructureServices(configuration);
        services.AddTransient<HealthFunction>();

        _services = services.BuildServiceProvider();
        _healthFunction = _services.GetRequiredService<HealthFunction>();
    }

    public void Dispose()
    {
        _services.Dispose();
    }

    [Fact]
    public void FunctionsHost_RegistersApplicationAndHealthCheckServices()
    {
        Assert.NotNull(_services.GetRequiredService<ICloudOpsService>());
        Assert.NotNull(_services.GetRequiredService<HealthCheckService>());
        Assert.NotNull(_healthFunction);
    }

    [Fact]
    public void Health_ReturnsServiceName()
    {
        var result = _healthFunction.Run(CreateRequest("/api/health"));

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
        Assert.NotNull(ok.Value);

        var service = ok.Value!.GetType().GetProperty("service")?.GetValue(ok.Value);
        Assert.Equal("CloudOps Intelligence Hub", service);
    }

    [Fact]
    public async Task HealthLive_WithoutSql_Returns200Healthy()
    {
        var result = await _healthFunction.Live(CreateRequest("/health/live"));

        var content = Assert.IsType<ContentResult>(result);
        Assert.Equal(StatusCodes.Status200OK, content.StatusCode);
        Assert.Equal("Healthy", content.Content);
        Assert.Equal("text/plain", content.ContentType);
    }

    [Fact]
    public async Task HealthReady_WithoutSql_Returns503Unhealthy()
    {
        var result = await _healthFunction.Ready(CreateRequest("/health/ready"));

        var content = Assert.IsType<ContentResult>(result);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, content.StatusCode);
        Assert.Equal("Unhealthy", content.Content);
        Assert.Equal("text/plain", content.ContentType);
    }

    private static HttpRequest CreateRequest(string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = path;
        return context.Request;
    }
}
