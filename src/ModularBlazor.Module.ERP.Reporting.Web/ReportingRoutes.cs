using Carter;
using ModularBlazor.Module.ERP.Reporting.Web.Endpoints;

namespace ModularBlazor.Module.ERP.Reporting.Web;

public sealed class ReportingRoutes : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // Problem details on the module's own groups (module code, unloads with it). One tag keeps one typed client (ReportingClient).
        DashboardEndpoints.Map(app.MapGroup("/dashboard").WithTags("Reporting").AddEndpointFilter<ReportingProblemsFilter>());
        SalesEndpoints.Map(app.MapGroup("/sales").WithTags("Reporting").AddEndpointFilter<ReportingProblemsFilter>());
        PayrollCostEndpoints.Map(app.MapGroup("/payroll-cost").WithTags("Reporting").AddEndpointFilter<ReportingProblemsFilter>());
        CashFlowEndpoints.Map(app.MapGroup("/cash-flow").WithTags("Reporting").AddEndpointFilter<ReportingProblemsFilter>());
    }
}
