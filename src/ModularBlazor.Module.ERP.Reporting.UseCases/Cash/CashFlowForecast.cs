using System.Globalization;
using ModularBlazor.Module.ERP.Reporting.Core.CashAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Reporting.UseCases.Companies;
using ModularBlazor.Module.ERP.Reporting.UseCases.Export;
using ModularBlazor.Module.ERP.Reporting.UseCases.Sales;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Cash;

/// <summary>
/// One week of the forecast: 7 days from <c>From</c> to <c>To</c>. Week 1 also holds everything already overdue (shown on its own in <see cref="CashFlowDto.Overdue"/>).
/// <c>PayrollProjected</c> is true when part of the payroll of the week is the projection of the latest known run, not a run Payroll has sent.
/// </summary>
public sealed record CashWeekDto(int Number, DateOnly From, DateOnly To, decimal Receipts, decimal Payments, decimal Payroll, decimal Net, decimal ClosingBalance, bool PayrollProjected);

/// <summary>What is already past its due date at the start: counted in week 1, shown here first. The documents are counted once each.</summary>
public sealed record CashOverdueDto(decimal Receipts, decimal Payments, int ReceiptDocuments, int PaymentDocuments);

public sealed record CashTotalsDto(decimal Receipts, decimal Payments, decimal Payroll, decimal Net, decimal ClosingBalance);

/// <summary>
/// The 13-week cash flow forecast of a company in its currency. <c>OtherCurrencyDocuments</c> and <c>OtherCurrencyPayrollRuns</c> are left out and counted;
/// <c>LaterDocuments</c> are due after the last week (<c>LaterReceipts</c> and <c>LaterPayments</c> add them up). <c>ProjectedPayrollMonths</c> month ends carry
/// <c>ProjectedPayrollAmount</c> each, projected from the run of <c>ProjectedFromRun</c> (an assumption). <c>OpeningBalance</c> is the bank balance at <c>GeneratedAt</c>.
/// </summary>
public sealed record CashFlowDto(
    string CompanyCode, string Currency, DateOnly AsOf, DateOnly HorizonEnd, decimal OpeningBalance, int BankAccounts, CashOverdueDto Overdue,
    IReadOnlyList<CashWeekDto> Weeks, CashTotalsDto Totals, decimal LowestBalance, int LowestWeek, bool LowestIsNegative,
    int OtherCurrencyDocuments, int OtherCurrencyPayrollRuns, int LaterDocuments, decimal LaterReceipts, decimal LaterPayments,
    int ProjectedPayrollMonths, decimal ProjectedPayrollAmount, string? ProjectedFromRun, DateTimeOffset GeneratedAt);

/// <summary>The figures of the forecast from the module's own rows. Pure, so it is tested without a database.</summary>
public static class CashFlowForecast
{
    public const int Weeks = 13;
    public const int HorizonDays = Weeks * 7;
    public const int MaxDaysFromToday = 30;

    /// <summary>Why an as-of date is refused, or null: it may be at most 30 days before or after today.</summary>
    public static string? CheckAsOf(DateOnly asOf, DateOnly today) =>
        Math.Abs(asOf.DayNumber - today.DayNumber) > MaxDaysFromToday ? $"The as-of date may be at most {MaxDaysFromToday} days before or after today." : null;

    /// <summary>Two decimals, and never a negative zero.</summary>
    public static decimal Clean(decimal value)
    {
        var rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);
        return rounded == 0m ? 0m : rounded;
    }

    /// <summary>The sum of the balances (debit less credit) of the ledger accounts of the active bank accounts, each ledger account once.</summary>
    public static (decimal Balance, int Accounts) OpeningBalance(IEnumerable<BankAccountCopy> banks, IEnumerable<LedgerBalance> balances)
    {
        var accounts = banks.Where(b => b.IsActive).Select(b => b.LedgerAccount).Distinct().ToList();
        var byAccount = balances.GroupBy(b => b.Account).ToDictionary(g => g.Key, g => g.Sum(b => b.Debit - b.Credit));
        return (Clean(accounts.Sum(a => byAccount.GetValueOrDefault(a))), accounts.Count);
    }

    /// <summary>What is still to come in or go out for one document: a receipt (customer side) or a payment, due on a day.</summary>
    public sealed record Flow(bool Receipt, DateOnly Due, decimal Amount);

    /// <summary>
    /// The open amounts of the company's documents in its currency: what is left of each invoice or bill after receipts, payments and notes (never below nothing); a note whose
    /// original is unknown stands on its own, negative. Documents in other currencies are left out and counted. Used by the forecast and by the dashboard's receivables and payables.
    /// </summary>
    public static (List<Flow> Flows, int OtherCurrency) OpenFlows(IEnumerable<OpenItemRow> items, IEnumerable<SettlementRow> settlements, string currency)
    {
        var all = items.ToList();
        var settled = settlements.GroupBy(s => (s.Side, s.DocumentNumber)).ToDictionary(g => g.Key, g => g.Sum(s => s.Amount));
        var documents = all.Where(i => !OpenSides.IsNote(i.Kind)).ToDictionary(i => (i.Side, i.Number), i => i);

        // A note takes from its original, when the original is known (arrival order does not matter: this is decided now). An unknown original: the note stands on its own.
        var reduction = new Dictionary<(string, string), decimal>();
        var orphans = new List<OpenItemRow>();
        foreach (var note in all.Where(i => OpenSides.IsNote(i.Kind)))
        {
            if (note.OriginalNumber is { } original && documents.ContainsKey((note.Side, original)))
                reduction[(note.Side, original)] = reduction.GetValueOrDefault((note.Side, original)) + note.Gross;
            else
                orphans.Add(note);
        }

        var other = 0;
        var flows = new List<Flow>();
        foreach (var d in documents.Values)
        {
            // What is left of a document: gross less what receipts or payments settled and what notes took, never below nothing.
            var remaining = Math.Max(0m, d.Gross - settled.GetValueOrDefault((d.Side, d.Number)) - reduction.GetValueOrDefault((d.Side, d.Number)));
            if (remaining == 0m) continue;
            if (!string.Equals(d.Currency, currency, StringComparison.OrdinalIgnoreCase)) { other++; continue; }
            flows.Add(new(d.Side == OpenSides.Sales, d.DueDate, remaining));
        }
        foreach (var n in orphans)
        {
            if (n.Gross == 0m) continue;
            if (!string.Equals(n.Currency, currency, StringComparison.OrdinalIgnoreCase)) { other++; continue; }
            flows.Add(new(n.Side == OpenSides.Sales, n.DueDate, -n.Gross));
        }
        return (flows, other);
    }

    public static CashFlowDto Build(
        string company, string currency, DateOnly asOf, DateTimeOffset now, IEnumerable<BankAccountCopy> banks, IEnumerable<LedgerBalance> balances,
        IEnumerable<OpenItemRow> items, IEnumerable<SettlementRow> settlements, IEnumerable<PayrollRunCopy> runs)
    {
        var (opening, bankCount) = OpeningBalance(banks, balances);
        var horizonEnd = asOf.AddDays(HorizonDays - 1);

        var (flows, other) = OpenFlows(items, settlements, currency);

        var receipts = new decimal[Weeks];
        var payments = new decimal[Weeks];
        var payroll = new decimal[Weeks];
        var projectedIn = new bool[Weeks];
        decimal overdueReceipts = 0m, overduePayments = 0m, laterReceipts = 0m, laterPayments = 0m;
        int overdueReceiptDocs = 0, overduePaymentDocs = 0, later = 0;
        foreach (var f in flows)
        {
            if (f.Due < asOf)
            {
                if (f.Receipt) { overdueReceipts += f.Amount; overdueReceiptDocs++; } else { overduePayments += f.Amount; overduePaymentDocs++; }
            }
            else if (f.Due > horizonEnd)
            {
                if (f.Receipt) laterReceipts += f.Amount; else laterPayments += f.Amount;
                later++;
            }
            else if (f.Receipt) receipts[(f.Due.DayNumber - asOf.DayNumber) / 7] += f.Amount;
            else payments[(f.Due.DayNumber - asOf.DayNumber) / 7] += f.Amount;
        }
        // Overdue is expected to come in (or go out) in the first week.
        receipts[0] += overdueReceipts;
        payments[0] += overduePayments;

        // Payroll: the runs Payroll has sent that fall in the horizon, then the latest run's net on each month end in the horizon that has no run yet.
        var mine = runs.Where(r => string.Equals(r.Currency, currency, StringComparison.OrdinalIgnoreCase)).ToList();
        var otherRuns = runs.Count() - mine.Count;
        foreach (var r in mine.Where(r => r.Date >= asOf && r.Date <= horizonEnd))
            payroll[(r.Date.DayNumber - asOf.DayNumber) / 7] += r.NetPay;
        var projectedMonths = 0;
        var projectedAmount = 0m;
        string? projectedFrom = null;
        if (mine.Count > 0)
        {
            var latest = mine.OrderBy(r => r.Date).ThenBy(r => r.Attempt).Last();
            var known = mine.Select(r => (r.Date.Year, r.Date.Month)).ToHashSet();
            for (var month = new DateOnly(asOf.Year, asOf.Month, 1); month <= horizonEnd; month = month.AddMonths(1))
            {
                var end = month.AddMonths(1).AddDays(-1);
                if (end < asOf || end > horizonEnd || known.Contains((month.Year, month.Month))) continue;
                payroll[(end.DayNumber - asOf.DayNumber) / 7] += latest.NetPay;
                projectedIn[(end.DayNumber - asOf.DayNumber) / 7] = true;
                projectedMonths++;
                projectedAmount = latest.NetPay;
                projectedFrom = latest.DocumentId;
            }
        }

        var weeks = new List<CashWeekDto>(Weeks);
        var closing = opening;
        for (var i = 0; i < Weeks; i++)
        {
            var from = asOf.AddDays(7 * i);
            var rec = Clean(receipts[i]);
            var pay = Clean(payments[i]);
            var pr = Clean(payroll[i]);
            var net = Clean(rec - pay - pr);
            closing = Clean(closing + net);
            weeks.Add(new(i + 1, from, from.AddDays(6), rec, pay, pr, net, closing, projectedIn[i]));
        }

        var lowest = weeks.MinBy(w => w.ClosingBalance)!; // MinBy keeps the first of equals
        var totals = new CashTotalsDto(
            Clean(weeks.Sum(w => w.Receipts)), Clean(weeks.Sum(w => w.Payments)), Clean(weeks.Sum(w => w.Payroll)), Clean(weeks.Sum(w => w.Net)), weeks[^1].ClosingBalance);
        return new(company, currency, asOf, horizonEnd, opening, bankCount,
            new(Clean(overdueReceipts), Clean(overduePayments), overdueReceiptDocs, overduePaymentDocs), weeks, totals, lowest.ClosingBalance, lowest.Number, lowest.ClosingBalance < 0m,
            other, otherRuns, later, Clean(laterReceipts), Clean(laterPayments), projectedMonths, Clean(projectedAmount), projectedFrom, now);
    }
}

public sealed record GetCashFlowForecastQuery(string Company, DateOnly? AsOf) : IQuery<Result<CashFlowDto>>;

/// <summary>Reads the company's rows and builds the forecast. Used by the screen's query and the Excel export, with the permission each needs.</summary>
public sealed class CashFlowService(
    CompanyAccess companies, IReadRepository<BankAccountCopy> banks, IReadRepository<LedgerBalance> balances, IReadRepository<OpenItemRow> items,
    IReadRepository<SettlementRow> settlements, IReadRepository<PayrollRunCopy> runs, TimeProvider clock)
{
    public async Task<Result<CashFlowDto>> BuildAsync(string company, DateOnly? asOf, string permission, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var start = asOf ?? today;
        if (CashFlowForecast.CheckAsOf(start, today) is { } problem) return Result<CashFlowDto>.Invalid(new ValidationError("asOf", problem));

        var found = await companies.RequireAsync(company, permission, ct);
        if (!found.IsSuccess) return found.As<CompanyCopy, CashFlowDto>();
        var code = found.Value.Code;

        return CashFlowForecast.Build(
            code, found.Value.BaseCurrency, start, now,
            await banks.ListAsync(new BankAccountCopiesOfCompanySpec(code), ct), await balances.ListAsync(new LedgerBalancesOfCompanySpec(code), ct),
            await items.ListAsync(new OpenItemsOfCompanySpec(code), ct), await settlements.ListAsync(new SettlementsOfCompanySpec(code), ct),
            await runs.ListAsync(new PayrollRunsOfCompanySpec(code), ct));
    }
}

public sealed class GetCashFlowForecastHandler(CashFlowService forecast) : IQueryHandler<GetCashFlowForecastQuery, Result<CashFlowDto>>
{
    public async ValueTask<Result<CashFlowDto>> Handle(GetCashFlowForecastQuery query, CancellationToken ct) =>
        await forecast.BuildAsync(query.Company, query.AsOf, ReportingPermissions.Read, ct);
}

public sealed record ExportCashFlowQuery(string Company, DateOnly? AsOf, bool Arabic) : IQuery<Result<ExportDto>>;

/// <summary>The forecast as a workbook. Needs <c>erp-reporting.export</c> for the company.</summary>
public sealed class ExportCashFlowHandler(CashFlowService forecast) : IQueryHandler<ExportCashFlowQuery, Result<ExportDto>>
{
    public async ValueTask<Result<ExportDto>> Handle(ExportCashFlowQuery query, CancellationToken ct)
    {
        var result = await forecast.BuildAsync(query.Company, query.AsOf, ReportingPermissions.Export, ct);
        return result.IsSuccess ? CashFlowExport.Build(result.Value, query.Arabic) : result.As<CashFlowDto, ExportDto>();
    }
}

public static class CashFlowExport
{
    public static ExportDto Build(CashFlowDto r, bool arabic)
    {
        string T(string en, string ar) => arabic ? ar : en;
        string Day(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        object?[] Cells(params object?[] cells) => cells;

        var rows = new List<SheetRow>
        {
            new([$"{T("Cash flow forecast, 13 weeks", "توقع التدفق النقدي لمدة 13 أسبوعا")} - {r.CompanyCode} - {r.Currency}"], true),
            new([T("Company", "الشركة"), r.CompanyCode]),
            new([T("Currency", "العملة"), r.Currency]),
            new([T("Period", "الفترة"), $"{Day(r.AsOf)} .. {Day(r.HorizonEnd)}"]),
            new([T("Opening balance", "الرصيد الافتتاحي"), r.OpeningBalance]),
            new([T("Generated at (UTC)", "وقت الإنشاء (UTC)"), r.GeneratedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)]),
            new([]),
            new(Cells(T("Week", "الأسبوع"), T("From", "من"), T("To", "إلى"), T("Receipts", "المقبوضات"), T("Payments", "المدفوعات"), T("Payroll", "الرواتب"), T("Net", "الصافي"),
                T("Closing balance", "الرصيد الختامي")), true),
            new(Cells(T("Overdue (counted in week 1)", "متأخر (يحتسب في الأسبوع 1)"), null, null, r.Overdue.Receipts, r.Overdue.Payments, null, null, null))
        };
        rows.AddRange(r.Weeks.Select(w => new SheetRow(Cells(
            w.PayrollProjected ? $"{w.Number} ({T("payroll projected", "رواتب متوقعة")})" : w.Number.ToString(CultureInfo.InvariantCulture),
            Day(w.From), Day(w.To), w.Receipts, w.Payments, w.Payroll, w.Net, w.ClosingBalance))));
        rows.Add(new(Cells(T("Total", "الإجمالي"), null, null, r.Totals.Receipts, r.Totals.Payments, r.Totals.Payroll, r.Totals.Net, r.Totals.ClosingBalance), true));
        rows.Add(new([]));
        rows.Add(new([T("Lowest closing balance", "أدنى رصيد ختامي"), r.LowestBalance, T("week", "الأسبوع"), r.LowestWeek]));
        if (r.LowestIsNegative) rows.Add(new([T("The balance goes below zero.", "الرصيد ينخفض إلى ما دون الصفر.")]));
        foreach (var note in Notes(r, T)) rows.Add(new([note]));

        var bytes = WorkbookWriter.Write([new(T("Cash flow", "التدفق النقدي"), rows)], arabic);
        return new ExportDto($"cash-flow-{r.CompanyCode}.xlsx", bytes);
    }

    /// <summary>The notes under the table, in the language <paramref name="t"/> picks.</summary>
    public static IEnumerable<string> Notes(CashFlowDto r, Func<string, string, string> t)
    {
        if (r.BankAccounts == 0) yield return t("No active bank account is known, so the opening balance is 0.", "لا يوجد حساب بنكي نشط معروف، لذا الرصيد الافتتاحي 0.");
        yield return t("The opening balance is the bank balance when this was made, whatever the as-of date.", "الرصيد الافتتاحي هو رصيد البنك وقت إعداد التقرير، مهما كان تاريخ البداية.");
        if (r.Overdue.ReceiptDocuments + r.Overdue.PaymentDocuments > 0)
            yield return t($"{r.Overdue.ReceiptDocuments + r.Overdue.PaymentDocuments} overdue documents are counted in week 1.", $"{r.Overdue.ReceiptDocuments + r.Overdue.PaymentDocuments} مستندات متأخرة تحتسب في الأسبوع 1.");
        if (r.ProjectedPayrollMonths > 0)
            yield return t($"Payroll for {r.ProjectedPayrollMonths} month ends is projected from the latest known run ({r.ProjectedFromRun}); it is an assumption.",
                $"رواتب {r.ProjectedPayrollMonths} من نهايات الأشهر متوقعة من آخر مسير معروف ({r.ProjectedFromRun}) وهي افتراض.");
        if (r.LaterDocuments > 0)
            yield return t($"{r.LaterDocuments} documents are due after the 13 weeks and are not in the table.", $"{r.LaterDocuments} مستندات تستحق بعد الأسابيع الثلاثة عشر وليست في الجدول.");
        if (r.OtherCurrencyDocuments > 0)
            yield return t($"{r.OtherCurrencyDocuments} documents in other currencies are left out.", $"{r.OtherCurrencyDocuments} مستندات بعملات أخرى مستبعدة.");
        if (r.OtherCurrencyPayrollRuns > 0)
            yield return t($"{r.OtherCurrencyPayrollRuns} payroll runs in other currencies are left out.", $"{r.OtherCurrencyPayrollRuns} مسيرات رواتب بعملات أخرى مستبعدة.");
    }
}
