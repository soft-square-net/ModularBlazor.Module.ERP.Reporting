using ModularBlazor.Module.ERP.Reporting.UseCases.Sales;

namespace ModularBlazor.Module.ERP.Reporting.Web.Endpoints;

/// <summary>Sales by customer, item or month, and its Excel file. <c>group</c> is customer (default), item or month; the period defaults to this year up to today.</summary>
public static class SalesEndpoints
{
    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapGet("/{company}", GetAsync).RequirePermission(ReportingPermissions.Read).WithName("Reporting_GetSalesReport");
        group.MapGet("/{company}/export", ExportAsync).RequirePermission(ReportingPermissions.Export).WithName("Reporting_ExportSalesReport");
    }

    private static async Task<Results<Ok<SalesReportDto>, ProblemHttpResult>> GetAsync(string company, ISender sender, CancellationToken ct, DateOnly? from = null, DateOnly? to = null, string? group = null) =>
        (await sender.Send(new GetSalesByCustomerAndItemQuery(company, from, to, group), ct)).ToOkResult();

    private static async Task<Results<Ok<ExportDto>, ProblemHttpResult>> ExportAsync(
        string company, ISender sender, CancellationToken ct, DateOnly? from = null, DateOnly? to = null, string? group = null, bool arabic = false) =>
        (await sender.Send(new ExportSalesQuery(company, from, to, group, arabic), ct)).ToOkResult();
}
