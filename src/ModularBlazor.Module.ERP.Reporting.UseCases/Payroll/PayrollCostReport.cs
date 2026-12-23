using ModularBlazor.Module.ERP.Reporting.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PayrollAggregate;
using ModularBlazor.Module.ERP.Reporting.UseCases.Companies;
using ModularBlazor.Module.ERP.Reporting.UseCases.Export;
using ModularBlazor.Module.ERP.Reporting.UseCases.Sales;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Payroll;

/// <summary>
/// One row of the payroll cost report. <c>Key</c> is the department's unit id (empty for "no department", shown with the key <see cref="PayrollCostReport.NoDepartment"/>)
/// or the month ("2027-06"). <c>TotalCost</c> is gross pay plus the employer's insurance share.
/// </summary>
public sealed record PayrollCostRowDto(
    string Key, string NameEn, string NameAr, int Headcount, decimal Gross, decimal EmployerInsurance, decimal TotalCost, decimal EmployeeInsurance, decimal IncomeTax,
    decimal Deductions, decimal NetPay);

/// <summary>
/// Payroll cost by department or month in the company's currency, from totals only. <c>Headcount</c> of a department row, and of the totals, is the latest month's
/// (<c>LatestMonth</c>); of a month row it is that month's. <c>OtherCurrencyRuns</c> counts months of runs not in the company's currency (left out).
/// </summary>
public sealed record PayrollCostReportDto(
    string CompanyCode, string Currency, DateOnly From, DateOnly To, string Group, string? LatestMonth, IReadOnlyList<PayrollCostRowDto> Rows, PayrollCostRowDto Totals,
    IReadOnlyList<PayrollCostRowDto> Months, int OtherCurrencyRuns, DateTimeOffset GeneratedAt);

public static class PayrollCostGroups
{
    public const string Department = "department";
    public const string Month = "month";

    /// <summary>The grouping named by a query (empty means department); null when it is neither.</summary>
    public static string? Parse(string? value) => string.IsNullOrWhiteSpace(value) ? Department : value.Trim().ToLowerInvariant() switch
    {
        Department => Department,
        Month => Month,
        _ => null
    };
}

/// <summary>The figures of the payroll cost report from the module's own rows. Pure, so it is tested without a database.</summary>
public static class PayrollCostReport
{
    public const string NoDepartment = "~none";
    public const int MaxYears = 5;

    /// <summary>The default period: the current calendar year up to today (a month counts when any of its days is in the period).</summary>
    public static (DateOnly From, DateOnly To) DefaultPeriod(DateOnly today) => (new DateOnly(today.Year, 1, 1), today);

    public static string? CheckPeriod(DateOnly from, DateOnly to) =>
        from > to ? "The period starts after it ends." : from.AddYears(MaxYears) < to ? $"The period is longer than {MaxYears} years." : null;

    public static PayrollCostReportDto Build(string company, string currency, DateOnly from, DateOnly to, string group, IEnumerable<PayrollCostRow> rows, DateTimeOffset now,
        IReadOnlyDictionary<string, UnitName>? names = null)
    {
        bool InPeriod(PayrollCostRow r) => r.Year * 12 + r.Month >= from.Year * 12 + from.Month && r.Year * 12 + r.Month <= to.Year * 12 + to.Month;
        var inPeriod = rows.Where(InPeriod).ToList();
        var mine = inPeriod.Where(r => string.Equals(r.Currency, currency, StringComparison.OrdinalIgnoreCase)).ToList();
        var other = inPeriod.Except(mine).Select(r => (r.Year, r.Month)).Distinct().Count();

        var latest = mine.Count == 0 ? (int?)null : mine.Max(r => r.Year * 12 + r.Month);
        var latestRows = latest is { } l ? mine.Where(r => r.Year * 12 + r.Month == l).ToList() : [];
        string? latestText = latest is { } m ? MonthText((m - 1) / 12, (m - 1) % 12 + 1) : null;

        // The newest path a department was seen under.
        var paths = mine.Where(r => r.DepartmentPath is not null).OrderBy(r => r.Year * 12 + r.Month).GroupBy(r => r.DepartmentKey).ToDictionary(g => g.Key, g => g.Last().DepartmentPath!);

        var byDepartment = mine.GroupBy(r => r.DepartmentKey).Select(g =>
        {
            // The unit's own name when Organization gave it; else the newest path the department was seen under, else its id.
            var name = g.Key.Length == 0 ? null : paths.GetValueOrDefault(g.Key) ?? g.Key;
            var unit = g.Key.Length == 0 ? null : names?.GetValueOrDefault(g.Key);
            var key = g.Key.Length == 0 ? NoDepartment : g.Key;
            return Sum(key, unit?.NameEn ?? name ?? "No department", unit?.NameAr ?? name ?? "بلا قسم", latestRows.Where(r => r.DepartmentKey == g.Key).Sum(r => r.Headcount), g);
        }).OrderBy(r => r.Key.StartsWith('~') ? 1 : 0).ThenByDescending(r => r.TotalCost).ThenBy(r => r.NameEn, StringComparer.Ordinal).ToList();

        var byMonth = mine.GroupBy(r => MonthText(r.Year, r.Month)).Select(g => Sum(g.Key, g.Key, g.Key, g.Sum(r => r.Headcount), g)).OrderBy(r => r.Key, StringComparer.Ordinal).ToList();

        var totals = Sum("", "Total", "الإجمالي", latestRows.Sum(r => r.Headcount), mine);
        return new(company, currency, from, to, group, latestText, group == PayrollCostGroups.Month ? byMonth : byDepartment, totals, byMonth, other, now);
    }

    private static PayrollCostRowDto Sum(string key, string nameEn, string nameAr, int headcount, IEnumerable<PayrollCostRow> rows)
    {
        var list = rows as IReadOnlyCollection<PayrollCostRow> ?? [.. rows];
        var gross = list.Sum(r => r.Gross);
        var employer = list.Sum(r => r.EmployerInsurance);
        return new(key, nameEn, nameAr, headcount, gross, employer, gross + employer, list.Sum(r => r.EmployeeInsurance), list.Sum(r => r.IncomeTax), list.Sum(r => r.Deductions), list.Sum(r => r.NetPay));
    }

    private static string MonthText(int year, int month) => $"{year:0000}-{month:00}";
}

public sealed record GetPayrollCostQuery(string Company, DateOnly? From, DateOnly? To, string? Group) : IQuery<Result<PayrollCostReportDto>>;

/// <summary>Reads the company's rows and builds the report. Used by both the screen's query and the Excel export, with the permission each needs.</summary>
public sealed class PayrollCostService(CompanyAccess companies, IReadRepository<PayrollCostRow> rows, IUnitNames unitNames, TimeProvider clock)
{
    public async Task<Result<PayrollCostReportDto>> BuildAsync(string company, DateOnly? from, DateOnly? to, string? group, string permission, CancellationToken ct)
    {
        if (PayrollCostGroups.Parse(group) is not { } grouping)
            return Result<PayrollCostReportDto>.Invalid(new ValidationError("group", "Group by department or month."));
        var now = clock.GetUtcNow();
        var (defaultFrom, defaultTo) = PayrollCostReport.DefaultPeriod(DateOnly.FromDateTime(now.UtcDateTime));
        var end = to ?? defaultTo;
        var start = from ?? (to is null ? defaultFrom : new DateOnly(end.Year, 1, 1));
        if (PayrollCostReport.CheckPeriod(start, end) is { } problem) return Result<PayrollCostReportDto>.Invalid(new ValidationError("period", problem));

        var found = await companies.RequireAsync(company, permission, ct);
        if (!found.IsSuccess) return found.As<CompanyCopy, PayrollCostReportDto>();
        var code = found.Value.Code;
        var list = await rows.ListAsync(new PayrollCostRowsOfCompanySpec(code, start, end), ct);
        // Names only for the department view, and only when some row has a department.
        var names = grouping == PayrollCostGroups.Department && list.Any(r => r.DepartmentKey.Length > 0) ? await unitNames.NamesAsync(ct) : null;
        return PayrollCostReport.Build(code, found.Value.BaseCurrency, start, end, grouping, list, now, names);
    }
}

public sealed class GetPayrollCostHandler(PayrollCostService report) : IQueryHandler<GetPayrollCostQuery, Result<PayrollCostReportDto>>
{
    public async ValueTask<Result<PayrollCostReportDto>> Handle(GetPayrollCostQuery query, CancellationToken ct) =>
        await report.BuildAsync(query.Company, query.From, query.To, query.Group, ReportingPermissions.Read, ct);
}

public sealed record ExportPayrollCostQuery(string Company, DateOnly? From, DateOnly? To, string? Group, bool Arabic) : IQuery<Result<ExportDto>>;

/// <summary>The report as a workbook. Needs <c>erp-reporting.export</c> for the company.</summary>
public sealed class ExportPayrollCostHandler(PayrollCostService report) : IQueryHandler<ExportPayrollCostQuery, Result<ExportDto>>
{
    public async ValueTask<Result<ExportDto>> Handle(ExportPayrollCostQuery query, CancellationToken ct)
    {
        var result = await report.BuildAsync(query.Company, query.From, query.To, query.Group, ReportingPermissions.Export, ct);
        return result.IsSuccess ? PayrollCostExport.Build(result.Value, query.Arabic) : result.As<PayrollCostReportDto, ExportDto>();
    }
}

public static class PayrollCostExport
{
    public static ExportDto Build(PayrollCostReportDto r, bool arabic)
    {
        string T(string en, string ar) => arabic ? ar : en;
        var byMonth = r.Group == PayrollCostGroups.Month;
        var title = $"{T("Payroll cost", "تكلفة الرواتب")} {(byMonth ? T("by month", "حسب الشهر") : T("by department", "حسب القسم"))} - {r.CompanyCode} - {r.Currency}";
        object?[] Cells(PayrollCostRowDto x, string name) =>
            [name, x.Headcount, x.Gross, x.EmployerInsurance, x.TotalCost, x.EmployeeInsurance, x.IncomeTax, x.Deductions, x.NetPay];

        SheetRow[] Header() =>
        [
            new([title], true),
            new([T("Company", "الشركة"), r.CompanyCode]),
            new([T("Currency", "العملة"), r.Currency]),
            new([T("Period", "الفترة"), $"{r.From:yyyy-MM-dd} .. {r.To:yyyy-MM-dd}"]),
            new([T("Generated at (UTC)", "وقت الإنشاء (UTC)"), r.GeneratedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)]),
            new([])
        ];
        object?[] Head(string first) =>
            [first, T("Headcount", "عدد الموظفين"), T("Gross pay", "إجمالي الأجور"), T("Employer insurance", "تأمينات صاحب العمل"), T("Total cost", "التكلفة الإجمالية"),
                T("Employee insurance", "تأمينات الموظف"), T("Income tax", "ضريبة الدخل"), T("Deductions", "الاستقطاعات"), T("Net pay", "صافي الأجور")];

        var rows = new List<SheetRow>(Header()) { new(Head(byMonth ? T("Month", "الشهر") : T("Department", "القسم")), true) };
        rows.AddRange(r.Rows.Select(x => new SheetRow(Cells(x, byMonth ? x.Key : arabic ? x.NameAr : x.NameEn))));
        rows.Add(new(Cells(r.Totals, T("Total", "الإجمالي")), true));
        rows.Add(new([]));
        if (r.LatestMonth is not null)
            rows.Add(new([T($"Headcount is that of {r.LatestMonth}, the latest month in the period.", $"عدد الموظفين هو عدد {r.LatestMonth}، آخر شهر في الفترة.")]));
        if (r.OtherCurrencyRuns > 0)
            rows.Add(new([T($"{r.OtherCurrencyRuns} months of runs in other currencies are left out.", $"{r.OtherCurrencyRuns} أشهر من مسيرات بعملات أخرى مستبعدة.")]));

        var months = new List<SheetRow>(Header()) { new(Head(T("Month", "الشهر")), true) };
        months.AddRange(r.Months.Select(x => new SheetRow(Cells(x, x.Key))));

        var bytes = WorkbookWriter.Write([new(T("Payroll cost", "تكلفة الرواتب"), rows), new(T("Months", "الأشهر"), months)], arabic);
        return new ExportDto($"payroll-cost-{r.CompanyCode}-{r.Group}.xlsx", bytes);
    }
}
