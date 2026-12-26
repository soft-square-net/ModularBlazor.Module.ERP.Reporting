using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using soft.square.net.WebApi.Contracts;
using ModularBlazor.Module.ERP.Reporting.Web.Configurations;

namespace ModularBlazor.Module.ERP.Reporting.Web;

public sealed class ReportingModule : IRuntimeModule
{
    public ModuleManifest Manifest { get; } = new("erp-reporting", "Reporting", "0.10.0", "erp-reporting")
    {
        Description = "ERP Reporting: reports across the other ERP modules, built from this module's own copies of their events. It owns no business data and publishes no events. R1: sales by customer, item and month, with an Excel file. R2: the 13-week cash flow forecast, with an Excel file. R3: payroll cost by department and month, from Payroll's totals only (never a person's pay), with an Excel file.",
        DefaultSettings = new Dictionary<string, string?> { ["Reporting:ApiBaseUrl"] = "" },
        Permissions = ReportingPermissions.All,
        Subscriptions = ReportingEvents.Subscriptions
    };

    public void ConfigureServices(IServiceCollection services, IConfiguration settings) => services.AddServiceConfigs(settings);
}
