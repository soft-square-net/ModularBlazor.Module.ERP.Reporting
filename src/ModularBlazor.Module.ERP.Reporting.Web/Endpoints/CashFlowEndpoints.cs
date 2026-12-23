using ModularBlazor.Module.ERP.Reporting.UseCases.Cash;
using ModularBlazor.Module.ERP.Reporting.UseCases.Sales;

namespace ModularBlazor.Module.ERP.Reporting.Web.Endpoints;

/// <summary>The 13-week cash flow forecast and its Excel file. <c>asOf</c> defaults to today and may be at most 30 days before or after it.</summary>
public static class CashFlowEndpoints
{
    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapGet("/{company}", GetAsync).RequirePermission(ReportingPermissions.Read).WithName("Reporting_GetCashFlow");
        group.MapGet("/{company}/export", ExportAsync).RequirePermission(ReportingPermissions.Export).WithName("Reporting_ExportCashFlow");
    }

    private static async Task<Results<Ok<CashFlowDto>, ProblemHttpResult>> GetAsync(string company, ISender sender, CancellationToken ct, DateOnly? asOf = null) =>
        (await sender.Send(new GetCashFlowForecastQuery(company, asOf), ct)).ToOkResult();

    private static async Task<Results<Ok<ExportDto>, ProblemHttpResult>> ExportAsync(string company, ISender sender, CancellationToken ct, DateOnly? asOf = null, bool arabic = false) =>
        (await sender.Send(new ExportCashFlowQuery(company, asOf, arabic), ct)).ToOkResult();
}
