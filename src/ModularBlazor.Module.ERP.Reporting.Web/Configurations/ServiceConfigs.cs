using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Infrastructure;
using ModularBlazor.Module.ERP.Reporting.UseCases;
using ModularBlazor.Module.ERP.Reporting.UseCases.Companies;

namespace ModularBlazor.Module.ERP.Reporting.Web.Configurations;

public static class ServiceConfigs
{
    public static IServiceCollection AddServiceConfigs(this IServiceCollection services, IConfiguration settings)
    {
        services.Configure<ReportingOptions>(settings.GetSection("Reporting"));
        services.AddInfrastructureServices();
        services.AddScoped<CompanyDirectory>();
        services.TryAddSingleton(TimeProvider.System);

        // Integration event handlers, by pattern; the same patterns are the manifest's Subscriptions.
        services.AddIntegrationHandler<CompanyChangedHandler>(ReportingEvents.CompanyChanged);

        services.AddMediatorSourceGen();
        return services;
    }
}
