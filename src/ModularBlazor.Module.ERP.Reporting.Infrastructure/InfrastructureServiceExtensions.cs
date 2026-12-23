using Microsoft.Extensions.DependencyInjection;
using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.Reporting.Infrastructure.Data;
using ModularBlazor.Module.ERP.Reporting.Infrastructure.Http;
using ModularBlazor.Module.ERP.Reporting.UseCases;

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure;

public static class InfrastructureServiceExtensions
{
    /// <summary>
    /// The module's data access, in the module's own container: the tenant DbContext, and through it
    /// <c>IRepository&lt;T&gt;</c> / <c>IReadRepository&lt;T&gt;</c> for every aggregate root, and the integration events
    /// (the inbox the host delivers subscribed events to; this module publishes nothing). The connection comes from the tenant.
    /// </summary>
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddTenantDbContext<ReportingDbContext>();
        services.AddIntegrationEvents<ReportingDbContext>(o => o.Source = "erp-reporting");
        services.AddHttpContextAccessor();
        services.AddHttpClient<ICompanyLookup, MasterDataCompanyLookup>();
        services.AddHttpClient<IUnitNames, OrganizationUnitNames>();
        return services;
    }
}
