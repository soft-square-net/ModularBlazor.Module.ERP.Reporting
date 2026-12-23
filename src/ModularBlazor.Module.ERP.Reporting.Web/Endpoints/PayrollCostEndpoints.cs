using ModularBlazor.Module.ERP.Reporting.UseCases.Payroll;
using ModularBlazor.Module.ERP.Reporting.UseCases.Sales;

namespace ModularBlazor.Module.ERP.Reporting.Web.Endpoints;

/// <summary>Payroll cost by department or month, and its Excel file. <c>group</c> is department (default) or month; the period defaults to this year up to today.</summary>
public static class PayrollCostEndpoints
{
    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapGet("/{company}", GetAsync).RequirePermission(ReportingPermissions.Read).WithName("Reporting_GetPayrollCost");
        group.MapGet("/{company}/export", ExportAsync).RequirePermission(ReportingPermissions.Export).WithName("Reporting_ExportPayrollCost");
    }

    private static async Task<Results<Ok<PayrollCostReportDto>, ProblemHttpResult>> GetAsync(string company, ISender sender, CancellationToken ct, DateOnly? from = null, DateOnly? to = null, string? group = null) =>
        (await sender.Send(new GetPayrollCostQuery(company, from, to, group), ct)).ToOkResult();

    private static async Task<Results<Ok<ExportDto>, ProblemHttpResult>> ExportAsync(
        string company, ISender sender, CancellationToken ct, DateOnly? from = null, DateOnly? to = null, string? group = null, bool arabic = false) =>
        (await sender.Send(new ExportPayrollCostQuery(company, from, to, group, arabic), ct)).ToOkResult();
}
