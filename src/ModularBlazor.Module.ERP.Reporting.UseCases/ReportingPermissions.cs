namespace ModularBlazor.Module.ERP.Reporting.UseCases;

public static class ReportingPermissions
{
    public const string Read = "erp-reporting.read";

    /// <summary>Declared from R0 so grants can be given early; nothing uses it until R1 adds the Excel files.</summary>
    public const string Export = "erp-reporting.export";

    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new(Read, "View the reports and the dashboard of the companies the user may see"),
        new(Export, "Download reports as Excel files (no report offers it before slice R1)")
    ];
}
