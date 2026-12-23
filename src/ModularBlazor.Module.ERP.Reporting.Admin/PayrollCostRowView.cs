using System.Globalization;
using System.Text.Json.Serialization;
using ModularBlazor.Module.ERP.Reporting.Client;

namespace ModularBlazor.Module.ERP.Reporting.Admin;

/// <summary>One row of the payroll cost table as the MudTail data table takes it: text cells, keys as the table's columns name them.</summary>
public sealed record PayrollCostTableRow(
    [property: JsonPropertyName("id")] string Id, [property: JsonPropertyName("name")] string Name, [property: JsonPropertyName("headcount")] string Headcount,
    [property: JsonPropertyName("gross")] string Gross, [property: JsonPropertyName("employer")] string Employer, [property: JsonPropertyName("cost")] string Cost,
    [property: JsonPropertyName("employee")] string Employee, [property: JsonPropertyName("tax")] string Tax, [property: JsonPropertyName("deductions")] string Deductions,
    [property: JsonPropertyName("net")] string Net);

/// <summary>How the payroll cost figures are written on the screen: two decimals for money, a whole number for the headcount.</summary>
public static class PayrollCostRowView
{
    public static string Money(decimal v) => v.ToString("N2", CultureInfo.InvariantCulture);

    public static string Count(int v) => v.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>The name is the department's path or the month; the special row "no department" has the key "~none".</summary>
    public static PayrollCostTableRow Of(PayrollCostRowDto x, bool arabic) =>
        new(x.Key.Length == 0 ? "-" : x.Key, arabic ? x.NameAr : x.NameEn, Count(x.Headcount), Money(x.Gross), Money(x.EmployerInsurance), Money(x.TotalCost),
            Money(x.EmployeeInsurance), Money(x.IncomeTax), Money(x.Deductions), Money(x.NetPay));
}
