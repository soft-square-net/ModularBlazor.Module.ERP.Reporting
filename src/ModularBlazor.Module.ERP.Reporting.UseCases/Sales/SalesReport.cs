using ModularBlazor.Module.ERP.Reporting.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.SalesAggregate;
using ModularBlazor.Module.ERP.Reporting.UseCases.Companies;
using ModularBlazor.Module.ERP.Reporting.UseCases.Export;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Sales;

/// <summary>
/// One row of the sales report. <c>Key</c> is the customer code, the item code or the month ("2027-03"); the special keys
/// <see cref="SalesReport.Unassigned"/> and <see cref="SalesReport.NoItem"/> stand for cost with no known customer or date, and for sales lines that name no item.
/// <c>MarginPercent</c> is null when the revenue is 0.
/// </summary>
public sealed record SalesRowDto(string Key, string NameEn, string NameAr, decimal Revenue, decimal Quantity, decimal Cost, decimal Margin, decimal? MarginPercent);

/// <summary>
/// Sales by customer, item or month in the company's currency. <c>Months</c> is the monthly series of the dated figures whatever the grouping.
/// <c>OtherCurrencyDocuments</c> counts sales documents in the period whose currency is not the company's (left out of every figure);
/// <c>UnassignedCostLines</c> counts delivery cost lines with no known customer or date (their cost is in the "unassigned" row).
/// </summary>
public sealed record SalesReportDto(
    string CompanyCode, string Currency, DateOnly From, DateOnly To, string Group, IReadOnlyList<SalesRowDto> Rows, SalesRowDto Totals,
    IReadOnlyList<SalesRowDto> Months, int OtherCurrencyDocuments, int UnassignedCostLines, DateTimeOffset GeneratedAt);

public static class SalesGroups
{
    public const string Customer = "customer";
    public const string Item = "item";
    public const string Month = "month";

    /// <summary>The grouping named by a query (empty means customer); null when it is none of the three.</summary>
    public static string? Parse(string? value) => string.IsNullOrWhiteSpace(value) ? Customer : value.Trim().ToLowerInvariant() switch
    {
        Customer => Customer,
        Item => Item,
        Month => Month,
        _ => null
    };
}

/// <summary>The figures of the sales report from the module's own rows. Pure, so it is tested without a database.</summary>
public static class SalesReport
{
    public const string Unassigned = "~unassigned";
    public const string NoItem = "~no-item";
    public const int MaxYears = 5;

    private sealed record Fact(string? Customer, string? Item, string? Month, decimal Revenue, decimal Quantity, decimal Cost);

    /// <summary>The default period: the current calendar year up to today.</summary>
    public static (DateOnly From, DateOnly To) DefaultPeriod(DateOnly today) => (new DateOnly(today.Year, 1, 1), today);

    /// <summary>Why a period is refused, or null.</summary>
    public static string? CheckPeriod(DateOnly from, DateOnly to) =>
        from > to ? "The period starts after it ends." : from.AddYears(MaxYears) < to ? $"The period is longer than {MaxYears} years." : null;

    /// <param name="sales">The company's sale rows (the period is applied again here).</param>
    /// <param name="costs">The company's delivery cost rows.</param>
    /// <param name="stockDates">Stock document number to its date.</param>
    /// <param name="orderCustomers">Sales order number to its customer code.</param>
    /// <param name="items">Item code to its names.</param>
    public static SalesReportDto Build(
        string company, string currency, DateOnly from, DateOnly to, string group, IEnumerable<SaleRow> sales, IEnumerable<DeliveryCostRow> costs,
        IReadOnlyDictionary<string, DateOnly> stockDates, IReadOnlyDictionary<string, string> orderCustomers, IReadOnlyDictionary<string, (string En, string Ar)> items, DateTimeOffset now)
    {
        var inPeriod = sales.Where(r => r.Date >= from && r.Date <= to).ToList();
        var mine = inPeriod.Where(r => string.Equals(r.Currency, currency, StringComparison.OrdinalIgnoreCase)).ToList();
        var other = inPeriod.Except(mine).Select(r => (r.Kind, r.Number)).Distinct().Count();

        var facts = new List<Fact>();
        foreach (var r in mine)
            facts.Add(new(r.PartyCode, r.ItemCode ?? NoItem, MonthOf(r.Date), r.Net, r.Quantity, 0m));

        var unassignedLines = 0;
        foreach (var c in costs)
        {
            var customer = orderCustomers.TryGetValue(c.OrderNumber, out var known) ? known : null;
            if (!stockDates.TryGetValue(c.DocumentNumber, out var date))
            {
                // No date yet: the cost cannot be placed in a period, so it waits in the unassigned row, whatever the grouping.
                facts.Add(new(null, null, null, 0m, 0m, c.Cost));
                unassignedLines++;
                continue;
            }
            if (date < from || date > to) continue;
            if (customer is null) unassignedLines++;
            facts.Add(new(customer, c.ItemCode, MonthOf(date), 0m, 0m, c.Cost));
        }

        var rows = Group(facts, group, sales, items);
        var months = Group(facts.Where(f => f.Month is not null).ToList(), SalesGroups.Month, sales, items).Where(r => r.Key != Unassigned).ToList();
        var totals = Row("", "Total", "الإجمالي", facts.Sum(f => f.Revenue), facts.Sum(f => f.Quantity), facts.Sum(f => f.Cost));
        return new(company, currency, from, to, group, rows, totals, months, other, unassignedLines, now);
    }

    public static SalesRowDto Row(string key, string nameEn, string nameAr, decimal revenue, decimal quantity, decimal cost) =>
        new(key, nameEn, nameAr, revenue, quantity, cost, revenue - cost, MarginPercent(revenue, revenue - cost));

    /// <summary>Margin as a percent of revenue, one decimal; null when there is no revenue.</summary>
    public static decimal? MarginPercent(decimal revenue, decimal margin) =>
        revenue == 0m ? null : Math.Round(100m * margin / revenue, 1, MidpointRounding.AwayFromZero);

    private static string MonthOf(DateOnly d) => $"{d.Year:0000}-{d.Month:00}";

    private static List<SalesRowDto> Group(List<Fact> facts, string group, IEnumerable<SaleRow> sales, IReadOnlyDictionary<string, (string En, string Ar)> items)
    {
        // A fact with no month (cost with no date) is always unassigned. Cost with a date but no customer is unassigned by customer only.
        string Key(Fact f) => group switch
        {
            SalesGroups.Item => f.Month is null ? Unassigned : f.Item ?? NoItem,
            SalesGroups.Month => f.Month ?? Unassigned,
            _ => f.Month is null || f.Customer is null ? Unassigned : f.Customer
        };

        // The newest names a customer was invoiced under.
        var customerNames = sales.Where(r => r.PartyNameEn is not null || r.PartyNameAr is not null).OrderBy(r => r.Date).ThenBy(r => r.Number)
            .GroupBy(r => r.PartyCode).ToDictionary(g => g.Key, g => (En: g.Last().PartyNameEn ?? g.Last().PartyNameAr!, Ar: g.Last().PartyNameAr ?? g.Last().PartyNameEn!));

        (string En, string Ar) Names(string key) => key switch
        {
            Unassigned => ("Unassigned", "غير محدد"),
            NoItem => ("No item", "بلا صنف"),
            _ when group == SalesGroups.Item => items.TryGetValue(key, out var item) && item.En.Length + item.Ar.Length > 0 ? (item.En.Length > 0 ? item.En : item.Ar, item.Ar.Length > 0 ? item.Ar : item.En) : (key, key),
            _ when group == SalesGroups.Customer => customerNames.TryGetValue(key, out var n) ? n : (key, key),
            _ => (key, key)
        };

        var rows = facts.GroupBy(Key).Select(g =>
        {
            var (en, ar) = Names(g.Key);
            return Row(g.Key, en, ar, g.Sum(f => f.Revenue), g.Sum(f => f.Quantity), g.Sum(f => f.Cost));
        });
        // Months in date order; customers and items by revenue, biggest first. The special rows come last.
        var special = (SalesRowDto r) => r.Key.StartsWith('~') ? 1 : 0;
        return group == SalesGroups.Month
            ? [.. rows.OrderBy(special).ThenBy(r => r.Key, StringComparer.Ordinal)]
            : [.. rows.OrderBy(special).ThenByDescending(r => r.Revenue).ThenBy(r => r.Key, StringComparer.Ordinal)];
    }
}

public sealed record GetSalesByCustomerAndItemQuery(string Company, DateOnly? From, DateOnly? To, string? Group) : IQuery<Result<SalesReportDto>>;

/// <summary>Reads the company's rows and builds the report. Used by both the screen's query and the Excel export, with the permission each needs.</summary>
public sealed class SalesReportService(
    CompanyAccess companies, IReadRepository<SaleRow> sales, IReadRepository<DeliveryCostRow> costs, IReadRepository<StockDocumentCopy> stockDocuments,
    IReadRepository<OrderCustomerCopy> orders, IReadRepository<ItemCopy> items, TimeProvider clock)
{
    public async Task<Result<SalesReportDto>> BuildAsync(string company, DateOnly? from, DateOnly? to, string? group, string permission, CancellationToken ct)
    {
        if (SalesGroups.Parse(group) is not { } grouping)
            return Result<SalesReportDto>.Invalid(new ValidationError("group", "Group by customer, item or month."));
        var now = clock.GetUtcNow();
        var (defaultFrom, defaultTo) = SalesReport.DefaultPeriod(DateOnly.FromDateTime(now.UtcDateTime));
        // Nothing given: this year up to today. Only an end given: that year's start to it. Only a start given: up to today.
        var end = to ?? defaultTo;
        var start = from ?? (to is null ? defaultFrom : new DateOnly(end.Year, 1, 1));
        if (SalesReport.CheckPeriod(start, end) is { } problem) return Result<SalesReportDto>.Invalid(new ValidationError("period", problem));

        var found = await companies.RequireAsync(company, permission, ct);
        if (!found.IsSuccess) return found.As<CompanyCopy, SalesReportDto>();
        var code = found.Value.Code;

        var saleRows = await sales.ListAsync(new SaleRowsInPeriodSpec(code, start, end), ct);
        var costRows = await costs.ListAsync(new DeliveryCostRowsOfCompanySpec(code), ct);
        var dates = (await stockDocuments.ListAsync(new StockDocumentsOfCompanySpec(code), ct)).ToDictionary(d => d.Number, d => d.Date);
        var customers = (await orders.ListAsync(new OrderCustomersOfCompanySpec(code), ct)).ToDictionary(o => o.OrderNumber, o => o.CustomerCode);
        var names = (await items.ListAsync(ct)).ToDictionary(i => i.Code, i => (i.NameEn, i.NameAr));
        return SalesReport.Build(code, found.Value.BaseCurrency, start, end, grouping, saleRows, costRows, dates, customers, names, now);
    }
}

public sealed class GetSalesByCustomerAndItemHandler(SalesReportService report) : IQueryHandler<GetSalesByCustomerAndItemQuery, Result<SalesReportDto>>
{
    public async ValueTask<Result<SalesReportDto>> Handle(GetSalesByCustomerAndItemQuery query, CancellationToken ct) =>
        await report.BuildAsync(query.Company, query.From, query.To, query.Group, ReportingPermissions.Read, ct);
}

public sealed record ExportDto(string FileName, byte[] Content);

public sealed record ExportSalesQuery(string Company, DateOnly? From, DateOnly? To, string? Group, bool Arabic) : IQuery<Result<ExportDto>>;

/// <summary>The report as a workbook. Needs <c>erp-reporting.export</c> for the company.</summary>
public sealed class ExportSalesHandler(SalesReportService report) : IQueryHandler<ExportSalesQuery, Result<ExportDto>>
{
    public async ValueTask<Result<ExportDto>> Handle(ExportSalesQuery query, CancellationToken ct)
    {
        var result = await report.BuildAsync(query.Company, query.From, query.To, query.Group, ReportingPermissions.Export, ct);
        return result.IsSuccess ? SalesExport.Build(result.Value, query.Arabic) : result.As<SalesReportDto, ExportDto>();
    }
}

public static class SalesExport
{
    public static ExportDto Build(SalesReportDto r, bool arabic)
    {
        string T(string en, string ar) => arabic ? ar : en;
        var groupText = r.Group switch { SalesGroups.Item => T("by item", "حسب الصنف"), SalesGroups.Month => T("by month", "حسب الشهر"), _ => T("by customer", "حسب العميل") };
        var keyHead = r.Group switch { SalesGroups.Item => T("Item", "الصنف"), SalesGroups.Month => T("Month", "الشهر"), _ => T("Customer", "العميل") };
        var title = $"{T("Sales", "المبيعات")} {groupText} - {r.CompanyCode} - {r.Currency}";
        object?[] Head(params string[] cells) => [.. cells];
        object?[] Cells(SalesRowDto x, string name) => [name, x.Key.StartsWith('~') ? null : x.Key, x.Revenue, x.Quantity, x.Cost, x.Margin, x.MarginPercent];

        SheetRow[] Header() =>
        [
            new([title], true),
            new([T("Company", "الشركة"), r.CompanyCode]),
            new([T("Currency", "العملة"), r.Currency]),
            new([T("Period", "الفترة"), $"{r.From:yyyy-MM-dd} .. {r.To:yyyy-MM-dd}"]),
            new([T("Generated at (UTC)", "وقت الإنشاء (UTC)"), r.GeneratedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)]),
            new([])
        ];
        var columns = Head(keyHead, T("Code", "الكود"), T("Revenue", "الإيراد"), T("Quantity", "الكمية"), T("Cost of goods sold", "تكلفة البضاعة المباعة"), T("Margin", "الهامش"), T("Margin (%)", "الهامش (%)"));

        var rows = new List<SheetRow>(Header()) { new(columns, true) };
        rows.AddRange(r.Rows.Select(x => new SheetRow(Cells(x, arabic ? x.NameAr : x.NameEn))));
        rows.Add(new(Cells(r.Totals, T("Total", "الإجمالي")), true));
        rows.Add(new([]));
        if (r.OtherCurrencyDocuments > 0)
            rows.Add(new([T($"{r.OtherCurrencyDocuments} documents in other currencies are left out.", $"{r.OtherCurrencyDocuments} مستندات بعملات أخرى مستبعدة.")]));
        if (r.UnassignedCostLines > 0)
            rows.Add(new([T($"{r.UnassignedCostLines} cost lines have no known customer or date (shown as unassigned).", $"{r.UnassignedCostLines} بنود تكلفة بلا عميل أو تاريخ معروف (تظهر كغير محدد).")]));

        var months = new List<SheetRow>(Header()) { new(Head(T("Month", "الشهر"), "", T("Revenue", "الإيراد"), T("Quantity", "الكمية"), T("Cost of goods sold", "تكلفة البضاعة المباعة"), T("Margin", "الهامش"), T("Margin (%)", "الهامش (%)")), true) };
        months.AddRange(r.Months.Select(x => new SheetRow(Cells(x, x.Key))));

        var bytes = WorkbookWriter.Write([new(T("Sales", "المبيعات"), rows), new(T("Months", "الأشهر"), months)], arabic);
        return new ExportDto($"sales-{r.CompanyCode}-{r.Group}.xlsx", bytes);
    }
}
