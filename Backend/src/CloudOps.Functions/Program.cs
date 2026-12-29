using System.Reflection;
using CloudOps.Application;
using CloudOps.Functions.Middleware;
using CloudOps.Http;
using CloudOps.Infrastructure;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// =====================================================================
// CloudOps.Functions — Azure Functions v4 Isolated Worker host.
//
// Hosting boundary:
//   React + TypeScript → Azure API Management → Azure Functions →
//     Clean Architecture → SQL Server / Azure integrations.
//
// ASP.NET Core integration is enabled so HTTP triggers can use
// HttpRequest and IResult. Application and Infrastructure services
// are reused unchanged. This is the sole business API host.
// =====================================================================

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

var entraIdOptions = new EntraIdOptions();
builder.Configuration.GetSection(EntraIdOptions.SectionName).Bind(entraIdOptions);
EnsureValidAuthentication(builder.Environment, entraIdOptions);
builder.Services.AddSingleton(entraIdOptions);
builder.Services.AddSingleton<IEntraTokenValidator, EntraJwtTokenValidator>();

builder.Services.AddSingleton<FunctionsCorrelationMiddleware>();
builder.Services.AddSingleton<FunctionsExceptionHandlingMiddleware>();
builder.Services.AddSingleton<FunctionsEntraAuthMiddleware>();
builder.Use(next =>
{
    return context =>
    {
        var middleware = context.InstanceServices.GetRequiredService<FunctionsCorrelationMiddleware>();
        return middleware.Invoke(context, next);
    };
});
builder.Use(next =>
{
    return context =>
    {
        var middleware = context.InstanceServices.GetRequiredService<FunctionsExceptionHandlingMiddleware>();
        return middleware.Invoke(context, next);
    };
});
builder.Use(next =>
{
    return context =>
    {
        var middleware = context.InstanceServices.GetRequiredService<FunctionsEntraAuthMiddleware>();
        return middleware.Invoke(context, next);
    };
});

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var appInsightsConnectionString =
    builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"] ??
    Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING");
if (!string.IsNullOrWhiteSpace(appInsightsConnectionString))
{
    builder.Services.AddApplicationInsightsTelemetryWorkerService();
    builder.Services.ConfigureFunctionsApplicationInsights();
}

builder.Services.AddApplicationServices();
// DbContext, repositories, and the SQL readiness check are registered
// even when the connection string is empty. Startup succeeds; readiness
// reports Unhealthy until SQL Server is reachable.
builder.Services.AddInfrastructureServices(builder.Configuration);
if (builder.Environment.IsDevelopment())
{
    ApplyTestStartup(builder.Services, builder.Configuration);
}

builder.Build().Run();

static void EnsureValidAuthentication(IHostEnvironment environment, EntraIdOptions options)
{
    // Azure leaves AZURE_FUNCTIONS_ENVIRONMENT unset, which resolves to Production.
    var errors = options.Validate(environment.IsProduction());
    if (errors.Count > 0)
    {
        throw new InvalidOperationException(
            "Invalid Entra ID configuration: " + string.Join(" ", errors));
    }
}

static void ApplyTestStartup(IServiceCollection services, IConfiguration configuration)
{
    // HTTP integration tests set this to a test assembly path. Only honored in Development.
    var startupAssemblyPath = Environment.GetEnvironmentVariable("CLOUDOPS_FUNCTIONS_TEST_STARTUP");
    if (string.IsNullOrWhiteSpace(startupAssemblyPath) || !File.Exists(startupAssemblyPath))
    {
        return;
    }

    var assembly = Assembly.LoadFrom(startupAssemblyPath);
    var startupType = assembly.GetType("CloudOps.Tests.Functions.FunctionsTestStartup", throwOnError: true);
    var configure = startupType!.GetMethod("Configure", BindingFlags.Public | BindingFlags.Static);
    configure!.Invoke(null, [services, configuration]);
}
