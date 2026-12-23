using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using soft.square.net.WebApi.Contracts;
using ModularBlazor.Module.ERP.Reporting.Web.Configurations;

namespace ModularBlazor.Module.ERP.Reporting.Web;

public sealed class ReportingModule : IRuntimeModule
{
    public ModuleManifest Manifest { get; } = new("erp-reporting", "Reporting", "0.1.0", "erp-reporting")
    {
        Description = "ERP Reporting: reports across the other ERP modules, built from this module's own copies of their events. It owns no business data and publishes no events. This slice has the module, its company copy and an empty dashboard.",
        DefaultSettings = new Dictionary<string, string?> { ["Reporting:ApiBaseUrl"] = "" },
        Permissions = ReportingPermissions.All,
        Subscriptions = ReportingEvents.Subscriptions
    };

    public void ConfigureServices(IServiceCollection services, IConfiguration settings) => services.AddServiceConfigs(settings);
}
