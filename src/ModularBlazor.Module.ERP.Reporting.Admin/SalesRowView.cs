using System.Globalization;
using System.Text.Json.Serialization;
using ModularBlazor.Module.ERP.Reporting.Client;

namespace ModularBlazor.Module.ERP.Reporting.Admin;

/// <summary>One row as the MudTail data table takes it: text cells, keys as the table's columns name them.</summary>
public sealed record SalesTableRow(
    [property: JsonPropertyName("id")] string Id, [property: JsonPropertyName("name")] string Name, [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("revenue")] string Revenue, [property: JsonPropertyName("quantity")] string Quantity, [property: JsonPropertyName("cost")] string Cost,
    [property: JsonPropertyName("margin")] string Margin, [property: JsonPropertyName("percent")] string Percent);

/// <summary>How the sales report's figures are written on the screen: two decimals for money, a margin percent with one, "-" when there is none.</summary>
public static class SalesRowView
{
    public static string Money(decimal v) => v.ToString("N2", CultureInfo.InvariantCulture);

    public static string Qty(decimal v) => v.ToString("#,##0.####", CultureInfo.InvariantCulture);

    public static string Percent(decimal? v) => v is { } p ? p.ToString("0.0", CultureInfo.InvariantCulture) + " %" : "-";

    /// <summary>Special rows (unassigned, no item) have a key starting with "~" and no code.</summary>
    public static SalesTableRow Of(SalesRowDto x, bool arabic) =>
        new(x.Key.Length == 0 ? "-" : x.Key, arabic ? x.NameAr : x.NameEn, x.Key.StartsWith('~') ? "" : x.Key, Money(x.Revenue), Qty(x.Quantity), Money(x.Cost), Money(x.Margin), Percent(x.MarginPercent));
}
