using CloudOps.Application.Interfaces;
using CloudOps.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CloudOps.Application;

/// <summary>
/// Application layer DI extensions.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddTransient<ICloudOpsService, CloudOpsService>();

        // TimeProvider is registered as a singleton so all scoped services share the same clock.
        services.AddSingleton(TimeProvider.System);

        // Incident use cases.
        services.AddScoped<IIncidentService, IncidentService>();

        // Investigation use cases.
        services.AddScoped<IInvestigationService, InvestigationService>();

        // Evidence and RCA use cases.
        services.AddScoped<IEvidenceService, EvidenceService>();
        services.AddScoped<IRcaAnalyzer, HeuristicRcaAnalyzer>();
        services.AddScoped<IRcaService, RcaService>();

        return services;
    }
}
