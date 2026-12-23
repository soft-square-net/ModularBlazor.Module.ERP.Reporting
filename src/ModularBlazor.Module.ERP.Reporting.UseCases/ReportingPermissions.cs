namespace ModularBlazor.Module.ERP.Reporting.UseCases;

public static class ReportingPermissions
{
    public const string Read = "erp-reporting.read";

    /// <summary>Download a report as an Excel file (R1 on). A grant is for the tenant or for one company.</summary>
    public const string Export = "erp-reporting.export";

    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new(Read, "View the reports and the dashboard of the companies the user may see"),
        new(Export, "Download reports as Excel files")
    ];
}
