using System.Globalization;
using System.Text.Json.Serialization;
using ModularBlazor.Module.ERP.Reporting.Client;

namespace ModularBlazor.Module.ERP.Reporting.Admin;

/// <summary>One row of the cash flow table as the MudTail data table takes it: text cells, keys as the table's columns name them.</summary>
public sealed record CashTableRow(
    [property: JsonPropertyName("id")] string Id, [property: JsonPropertyName("week")] string Week, [property: JsonPropertyName("period")] string Period,
    [property: JsonPropertyName("receipts")] string Receipts, [property: JsonPropertyName("payments")] string Payments, [property: JsonPropertyName("payroll")] string Payroll,
    [property: JsonPropertyName("net")] string Net, [property: JsonPropertyName("closing")] string Closing);

/// <summary>How the forecast's figures are written on the screen: two decimals for money, "-" for what the overdue row does not have.</summary>
public static class CashRowView
{
    public static string Money(decimal v) => v.ToString("N2", CultureInfo.InvariantCulture);

    private static string Day(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>The overdue row: receipts and payments already past due (they are counted in week 1 as well); it has no period, payroll or balance.</summary>
    public static CashTableRow OfOverdue(CashOverdueDto o, string label) => new("overdue", label, "-", Money(o.Receipts), Money(o.Payments), "-", "-", "-");

    /// <param name="projectedLabel">The week's label when part of its payroll is a projection (the week number is part of it).</param>
    public static CashTableRow Of(CashWeekDto w, string projectedLabel) =>
        new($"w{w.Number}", w.PayrollProjected ? projectedLabel : w.Number.ToString(CultureInfo.InvariantCulture), $"{Day(w.From)} .. {Day(w.To)}",
            Money(w.Receipts), Money(w.Payments), Money(w.Payroll), Money(w.Net), Money(w.ClosingBalance));
}
