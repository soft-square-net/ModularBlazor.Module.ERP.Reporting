using System.Globalization;
using ModularBlazor.Module.ERP.Reporting.Core.BudgetAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.CashAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.DepreciationAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.ExpenseAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.GroupRunAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.BankReconciliationAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.TaxReturnAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PayrollAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PipelineAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.ProductionAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.ProjectAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.SalesAggregate;
using ModularBlazor.Module.ERP.Reporting.UseCases.Cash;
using ModularBlazor.Module.ERP.Reporting.UseCases.Companies;
using ModularBlazor.Module.ERP.Reporting.UseCases.Sales;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Dashboard;

/// <summary>
/// One figure on the dashboard. <c>Value</c> is the figure with the company's currency (or "-" when <c>HasData</c> is false: the source module has not sent anything yet,
/// which is not the same as zero). <c>DetailEn</c> and <c>DetailAr</c> are one line under it. <c>DrillTo</c> is the screen that shows the figure's documents, relative to the site root.
/// </summary>
public sealed record DashboardTileDto(string Code, string TitleEn, string TitleAr, string Value, string? DrillTo, bool HasData, string? DetailEn, string? DetailAr);

/// <summary>The owner dashboard of a company, in the company's currency: up to fifteen tiles, in the order of <see cref="DashboardTiles.Codes"/>: only those the user may see in their source module (<see cref="DashboardTiles.SourcePermissions"/>).</summary>
public sealed record DashboardDto(string CompanyCode, string NameEn, string NameAr, string BaseCurrency, DateTimeOffset GeneratedAt, IReadOnlyList<DashboardTileDto> Tiles);

/// <summary>What the tiles are made from: the module's own rows of one company.</summary>
public sealed record DashboardInputs(
    IReadOnlyList<BankAccountCopy> Banks, IReadOnlyList<LedgerBalance> Balances, IReadOnlyList<OpenItemRow> Items, IReadOnlyList<SettlementRow> Settlements,
    bool AnySales, IReadOnlyList<SaleRow> MonthSales, IReadOnlyList<DeliveryCostRow> Costs, IReadOnlyList<StockDocumentCopy> StockDocuments,
    IReadOnlyList<PayrollCostRow> PayrollRows, IReadOnlyList<OpportunityCopy> Opportunities, IReadOnlyList<DepreciationRow> Depreciation, IReadOnlyList<ExpenseRow> Expenses,
    IReadOnlyList<BudgetPlanRow>? Plans = null, IReadOnlyList<ActualMonth>? ActualMonths = null, IReadOnlyList<AccountTypeCopy>? AccountTypes = null, IReadOnlyList<ProductionOrderRow>? Production = null, IReadOnlyList<ProjectRow>? Projects = null, IReadOnlyList<GroupRunRow>? GroupRuns = null, IReadOnlyList<TaxReturnRow>? TaxReturns = null, IReadOnlyList<BankReconciliationRow>? BankReconciliations = null);

/// <summary>The tiles from the module's own rows. Pure, so it is tested without a database. Money is shown to two decimals in the company's currency.</summary>
public static class DashboardTiles
{
    public const string Cash = "cash";
    public const string Receivables = "receivables";
    public const string Payables = "payables";
    public const string Sales = "sales";
    public const string Stock = "stock";
    public const string Payroll = "payroll";
    public const string Pipeline = "pipeline";
    public const string Depreciation = "depreciation";
    public const string Expenses = "expenses";
    public const string Budget = "budget";
    public const string Production = "production";
    public const string Projects = "projects";
    public const string Group = "group";
    public const string Tax = "tax";
    public const string Bank = "bank";

    /// <summary>
    /// The permission a tile's source module asks for the same figures (phase 11, H4). The dashboard shows a tile only to a user who holds it for the company too, so the card
    /// is never a way to see a figure the module's own screen would refuse. Reporting's own read permission is checked first, for the whole dashboard.
    /// </summary>
    public static IReadOnlyDictionary<string, string> SourcePermissions { get; } = new Dictionary<string, string>
    {
        [Cash] = "erp-finance.bank.read", [Receivables] = "erp-finance.sales.read", [Payables] = "erp-finance.purchases.read", [Sales] = "erp-sales.orders.read",
        [Stock] = "erp-inventory.stock.read", [Payroll] = "erp-payroll.run.read", [Pipeline] = "erp-crm.opportunity.read", [Depreciation] = "erp-fixedassets.runs.read", [Expenses] = "erp-expenses.claims.read",
        [Budget] = "erp-budgeting.budgets.read", [Production] = "erp-manufacturing.orders.read", [Projects] = "erp-projects.reports.read", [Group] = "erp-consolidation.runs.read", [Tax] = "erp-tax.returns.read", [Bank] = "erp-finance.reconciliation.read"
    };

    public static IReadOnlyList<string> Codes { get; } = [Cash, Receivables, Payables, Sales, Stock, Payroll, Pipeline, Depreciation, Expenses, Budget, Production, Projects, Group, Tax, Bank];

    public const string NoValue = "-";

    public static string Money(decimal value, string currency)
    {
        var rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);
        return $"{(rounded == 0m ? 0m : rounded).ToString("N2", CultureInfo.InvariantCulture)} {currency}";
    }

    private static string Count(int n) => n.ToString(CultureInfo.InvariantCulture);

    public static IReadOnlyList<DashboardTileDto> Build(string company, string currency, DateTimeOffset now, DashboardInputs i)
    {
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var (flows, otherDocs) = CashFlowForecast.OpenFlows(i.Items, i.Settlements, currency);
        return
        [
            CashTile(currency, i), OpenTile(true, currency, today, flows, otherDocs, i), OpenTile(false, currency, today, flows, otherDocs, i), SalesTile(company, currency, now, today, i),
            StockTile(currency, i), PayrollTile(currency, i), PipelineTile(currency, i), DepreciationTile(currency, today, i), ExpensesTile(currency, today, i), BudgetTile(currency, today, i), ProductionTile(currency, today, i), ProjectsTile(currency, today, i), GroupTile(i), TaxTile(currency, i), BankTile(currency, i)
        ];
    }

    private static DashboardTileDto None(string code, string en, string ar, string? drill, string detailEn, string detailAr) =>
        new(code, en, ar, NoValue, drill, false, detailEn, detailAr);

    private static DashboardTileDto CashTile(string currency, DashboardInputs i)
    {
        var (balance, accounts) = CashFlowForecast.OpeningBalance(i.Banks, i.Balances);
        if (accounts == 0) return None(Cash, "Cash", "النقدية", "erp-reporting/cash-flow", "No bank account is known yet.", "لا يوجد حساب بنكي معروف بعد.");
        return new(Cash, "Cash", "النقدية", Money(balance, currency), "erp-reporting/cash-flow", true,
            $"Bank balance of {Count(accounts)} account(s)", $"رصيد البنك في {Count(accounts)} حساب");
    }

    private static DashboardTileDto OpenTile(bool receivable, string currency, DateOnly today, List<CashFlowForecast.Flow> allFlows, int otherDocs, DashboardInputs i)
    {
        var (code, en, ar) = receivable ? (Receivables, "Receivables", "المستحق على العملاء") : (Payables, "Payables", "المستحق للموردين");
        var side = receivable ? OpenSides.Sales : OpenSides.Purchase;
        const string drill = "erp-finance/ageing";
        if (!i.Items.Any(r => r.Side == side))
            return None(code, en, ar, drill, receivable ? "No invoice has been posted yet." : "No bill has been posted yet.", receivable ? "لم تُرحَّل فواتير بعد." : "لم تُرحَّل فواتير موردين بعد.");

        var flows = allFlows.Where(f => f.Receipt == receivable).ToList();
        var total = flows.Sum(f => f.Amount);
        var overdue = flows.Where(f => f.Due < today).Sum(f => f.Amount);
        var detailEn = $"Overdue {Money(overdue, currency)}";
        var detailAr = $"متأخر {Money(overdue, currency)}";
        if (otherDocs > 0)
        {
            detailEn += $"; {Count(otherDocs)} document(s) in other currencies left out";
            detailAr += $"؛ {Count(otherDocs)} مستند بعملات أخرى مستبعد";
        }
        return new(code, en, ar, Money(total, currency), drill, true, detailEn, detailAr);
    }

    private static DashboardTileDto SalesTile(string company, string currency, DateTimeOffset now, DateOnly today, DashboardInputs i)
    {
        const string drill = "erp-reporting/sales";
        if (!i.AnySales) return None(Sales, "Sales this month", "مبيعات هذا الشهر", drill, "No invoice has been posted yet.", "لم تُرحَّل فواتير بعد.");
        var from = new DateOnly(today.Year, today.Month, 1);
        var dates = i.StockDocuments.ToDictionary(d => d.Number, d => d.Date);
        var report = SalesReport.Build(company, currency, from, today, SalesGroups.Month, i.MonthSales, i.Costs, dates, new Dictionary<string, string>(), new Dictionary<string, (string, string)>(), now);
        var t = report.Totals;
        var percent = t.MarginPercent is { } p ? $" ({p.ToString("0.0", CultureInfo.InvariantCulture)}%)" : "";
        return new(Sales, "Sales this month", "مبيعات هذا الشهر", Money(t.Revenue, currency), drill, true,
            $"Margin {Money(t.Margin, currency)}{percent}", $"الهامش {Money(t.Margin, currency)}{percent}");
    }

    private static DashboardTileDto StockTile(string currency, DashboardInputs i)
    {
        const string drill = "erp-inventory/stock-value";
        var known = i.StockDocuments.Where(d => d.ValueKnown).ToList();
        if (known.Count == 0) return None(Stock, "Stock value", "قيمة المخزون", drill, "No stock document with a value has arrived yet.", "لم تصل بعد مستندات مخزون بقيمها.");
        var unknown = i.StockDocuments.Count - known.Count;
        var detailEn = $"{Count(known.Count)} stock document(s)";
        var detailAr = $"{Count(known.Count)} مستند مخزون";
        if (unknown > 0)
        {
            detailEn += $"; {Count(unknown)} without a value yet";
            detailAr += $"؛ {Count(unknown)} بلا قيمة بعد";
        }
        return new(Stock, "Stock value", "قيمة المخزون", Money(known.Sum(d => d.Value), currency), drill, true, detailEn, detailAr);
    }

    private static DashboardTileDto PayrollTile(string currency, DashboardInputs i)
    {
        const string drill = "erp-reporting/payroll-cost";
        var months = i.PayrollRows.Where(r => string.Equals(r.Currency, currency, StringComparison.OrdinalIgnoreCase)).GroupBy(r => r.Year * 12 + r.Month)
            .Where(g => g.Sum(r => r.Headcount) > 0).OrderBy(g => g.Key).ToList();
        if (months.Count == 0) return None(Payroll, "Payroll cost", "تكلفة الرواتب", drill, "No posted payroll run has arrived yet.", "لم يصل بعد مسير رواتب مرحَّل.");
        var latest = months[^1];
        var first = latest.First();
        var month = $"{first.Year:0000}-{first.Month:00}";
        var heads = latest.Sum(r => r.Headcount);
        return new(Payroll, "Payroll cost", "تكلفة الرواتب", Money(latest.Sum(r => r.TotalCost), currency), drill, true,
            $"{month}, {Count(heads)} employee(s)", $"{month}، {Count(heads)} موظف");
    }

    /// <summary>The latest month with depreciation from a booked run, and the year to date. Totals per asset class only, so no asset's figures are here.</summary>
    private static DashboardTileDto DepreciationTile(string currency, DateOnly today, DashboardInputs i)
    {
        const string drill = "erp-fixedassets/reports";
        var months = i.Depreciation.Where(r => string.Equals(r.Currency, currency, StringComparison.OrdinalIgnoreCase)).GroupBy(r => r.Year * 12 + r.Month)
            .Where(g => g.Sum(r => r.Amount) != 0m).OrderBy(g => g.Key).ToList();
        if (months.Count == 0) return None(Depreciation, "Depreciation", "الإهلاك", drill, "No booked depreciation run has arrived yet.", "لم تصل بعد دورة إهلاك مرحَّلة.");
        var latest = months[^1];
        var first = latest.First();
        var month = $"{first.Year:0000}-{first.Month:00}";
        var classes = latest.Count(r => r.Amount != 0m);
        var thisYear = months.Where(g => g.First().Year == today.Year).Sum(g => g.Sum(r => r.Amount));
        return new(Depreciation, "Depreciation", "الإهلاك", Money(latest.Sum(r => r.Amount), currency), drill, true,
            $"{month}, {Count(classes)} class(es); {today.Year} to date {Money(thisYear, currency)}", $"{month}، {Count(classes)} فئة؛ {today.Year} حتى الآن {Money(thisYear, currency)}");
    }

    /// <summary>The month of the latest booked claim and the year to date, from totals per category and claim (never a line or a person).</summary>
    private static DashboardTileDto ExpensesTile(string currency, DateOnly today, DashboardInputs i)
    {
        const string drill = "erp-expenses/reports";
        var rows = i.Expenses.Where(r => r.Amount != 0m && string.Equals(r.Currency, currency, StringComparison.OrdinalIgnoreCase)).ToList();
        if (rows.Count == 0) return None(Expenses, "Expenses", "المصروفات", drill, "No booked expense claim has arrived yet.", "لم تصل بعد مطالبة مصروفات مرحَّلة.");
        var latest = rows.Max(r => r.Date.Year * 12 + r.Date.Month);
        var ofMonth = rows.Where(r => r.Date.Year * 12 + r.Date.Month == latest).ToList();
        var first = ofMonth[0].Date;
        var month = $"{first.Year:0000}-{first.Month:00}";
        var claims = ofMonth.Select(r => r.ClaimId).Distinct().Count();
        var thisYear = rows.Where(r => r.Date.Year == today.Year).Sum(r => r.Amount);
        return new(Expenses, "Expenses", "المصروفات", Money(ofMonth.Sum(r => r.Amount), currency), drill, true,
            $"{month}, {Count(claims)} claim(s); {today.Year} to date {Money(thisYear, currency)}", $"{month}، {Count(claims)} مطالبة؛ {today.Year} حتى الآن {Money(thisYear, currency)}");
    }

    /// <summary>
    /// Expense spent so far this year against the expense plan of the newest approved budget of the year, through the current month, as a percent. Expenses are the accounts the chart types as Expense,
    /// debits less credits, whether or not the budget names them (the same figure as Budgeting's comparison). Revenue is not in it.
    /// </summary>
    private static DashboardTileDto BudgetTile(string currency, DateOnly today, DashboardInputs i)
    {
        const string drill = "erp-budgeting/budgets";
        var plan = (i.Plans ?? []).Where(r => r.IsApproved && r.Year == today.Year && string.Equals(r.Currency, currency, StringComparison.OrdinalIgnoreCase)).ToList();
        if (plan.Count == 0) return None(Budget, "Budget used", "المستخدم من الموازنة", drill, $"No approved budget for {today.Year} has arrived yet.", $"لم تصل بعد موازنة معتمدة لسنة {today.Year}.");
        var budgetId = plan.Max(r => r.BudgetId);
        var ofBudget = plan.Where(r => r.BudgetId == budgetId).ToList();
        var name = ofBudget[0].Name;
        var planned = ofBudget.Where(r => r.Month <= today.Month).Sum(r => r.Expense);
        var expenseAccounts = (i.AccountTypes ?? []).Where(a => a.IsExpense).Select(a => a.Code).ToHashSet();
        var spent = (i.ActualMonths ?? []).Where(m => m.Year == today.Year && m.Month <= today.Month && expenseAccounts.Contains(m.Account)).Sum(m => m.Debit - m.Credit);
        var amounts = $"{Money(spent, currency)} of {Money(planned, currency)}";
        var amountsAr = $"{Money(spent, currency)} من {Money(planned, currency)}";
        if (planned == 0m)
            return new(Budget, "Budget used", "المستخدم من الموازنة", Money(spent, currency), drill, true,
                $"{name}: no expense budgeted through month {today.Month}", $"{name}: لا مصروفات موازنة حتى الشهر {today.Month}");
        var percent = Math.Round(spent / planned * 100m, 1, MidpointRounding.AwayFromZero).ToString("0.0", CultureInfo.InvariantCulture) + "%";
        return new(Budget, "Budget used", "المستخدم من الموازنة", percent, drill, true, $"{name}: {amounts} through month {today.Month}", $"{name}: {amountsAr} حتى الشهر {today.Month}");
    }

    /// <summary>
    /// Orders in progress, with what is waiting and what was completed this month at what it cost (materials issued and operations worked), from totals per order (never a line, a lot
    /// or a person).
    /// </summary>
    private static DashboardTileDto ProductionTile(string currency, DateOnly today, DashboardInputs i)
    {
        const string drill = "erp-manufacturing/reports";
        var rows = (i.Production ?? []).Where(r => string.Equals(r.Currency, currency, StringComparison.OrdinalIgnoreCase)).ToList();
        if (rows.Count == 0) return None(Production, "Production", "الإنتاج", drill, "No production order has arrived yet.", "لم يصل بعد أمر تشغيل.");
        var running = rows.Count(r => r.Status == ProductionOrderRow.InProgress);
        var waiting = rows.Count(r => r.Status == ProductionOrderRow.Released);
        var done = rows.Where(r => r.Status == ProductionOrderRow.Completed && r.CompletedOn is { } on && on.Year == today.Year && on.Month == today.Month).ToList();
        var cost = Money(done.Sum(r => r.Cost), currency);
        return new(Production, "Production", "الإنتاج", Count(running), drill, true,
            $"{Count(running)} in progress, {Count(waiting)} released; {Count(done.Count)} completed this month, cost {cost}", $"{Count(running)} قيد التنفيذ، {Count(waiting)} صادر؛ {Count(done.Count)} مكتمل هذا الشهر، التكلفة {cost}");
    }

    /// <summary>
    /// The active projects, with what this month billed, cost and left as margin over all projects, from totals per project and month (never a person, a rate or a line). Cost is the approved
    /// hours at their cost rates, the booked expense claims and the supplier bills; billed is the posted invoices less credit notes, by the invoice's month.
    /// </summary>
    private static DashboardTileDto ProjectsTile(string currency, DateOnly today, DashboardInputs i)
    {
        const string drill = "erp-projects/reports";
        var rows = (i.Projects ?? []).Where(r => string.Equals(r.Currency, currency, StringComparison.OrdinalIgnoreCase)).ToList();
        if (rows.Count == 0) return None(Projects, "Projects", "المشاريع", drill, "No project has arrived from Projects yet.", "لم يصل بعد مشروع من المشاريع.");
        var active = rows.Count(r => r.Status == ProjectRow.Active);
        var month = rows.SelectMany(r => r.Months).Where(m => m.Year == today.Year && m.Month == today.Month).ToList();
        var (billed, cost) = (month.Sum(m => m.Billed), month.Sum(m => m.Cost));
        var (b, c, margin) = (Money(billed, currency), Money(cost, currency), Money(billed - cost, currency));
        return new(Projects, "Projects", "المشاريع", Count(active), drill, true,
            $"{Count(active)} active; this month billed {b}, cost {c}, margin {margin}", $"{Count(active)} نشط؛ هذا الشهر المفوتر {b}، التكلفة {c}، الهامش {margin}");
    }

    /// <summary>
    /// The group the company is the parent of: the profit so far this year, after eliminations, of its latest final consolidation run, in the group's own currency (which may not be the
    /// company's). With several groups the value is how many have a final run and the detail lists each one's latest. Never a member, an account or a rate.
    /// </summary>
    private static DashboardTileDto GroupTile(DashboardInputs i)
    {
        const string drill = "erp-consolidation/runs";
        var latest = (i.GroupRuns ?? []).Where(r => r.Status == GroupRunRow.Final).GroupBy(r => r.GroupCode)
            .Select(g => g.OrderByDescending(r => r.Year).ThenByDescending(r => r.Month).First()).OrderBy(r => r.GroupCode, StringComparer.Ordinal).ToList();
        if (latest.Count == 0) return None(Group, "Group", "المجموعة", drill, "No final consolidation run has arrived from Consolidation yet.", "لم تصل بعد تشغيلة توحيد نهائية من التوحيد.");
        string One(GroupRunRow r) => $"{r.GroupCode} {r.Year}-{r.Month:00}: {Money(r.Profit, r.Currency)}";
        if (latest.Count == 1)
        {
            var r = latest[0];
            return new(Group, "Group", "المجموعة", Money(r.Profit, r.Currency), drill, true,
                $"Group {r.GroupCode}, profit this year to {r.Year}-{r.Month:00}: revenue {Money(r.Revenue, r.Currency)}, expenses {Money(r.Expenses, r.Currency)}",
                $"المجموعة {r.GroupCode}، ربح السنة حتى {r.Year}-{r.Month:00}: الإيرادات {Money(r.Revenue, r.Currency)}، المصروفات {Money(r.Expenses, r.Currency)}");
        }
        var list = string.Join("; ", latest.Take(3).Select(One));
        return new(Group, "Group", "المجموعة", Count(latest.Count), drill, true, $"{Count(latest.Count)} groups with a final run: {list}", $"{Count(latest.Count)} مجموعات لها تشغيلة نهائية: {list}");
    }

    /// <summary>
    /// The latest filed VAT return (by period): what it came to pay, in the company's currency. The detail has its period, its revision (an amendment says so) and its output, input and what
    /// is carried forward. A period filed again replaces its row. Never a box, a document or a party.
    /// </summary>
    private static DashboardTileDto TaxTile(string currency, DashboardInputs i)
    {
        const string drill = "erp-tax/returns";
        var latest = (i.TaxReturns ?? []).OrderByDescending(r => r.Year).ThenByDescending(r => r.Period).FirstOrDefault();
        if (latest is null) return None(Tax, "Tax", "الضرائب", drill, "No filed VAT return has arrived from Tax yet.", "لم يصل بعد إقرار ضريبة قيمة مضافة مقدم من الضرائب.");
        var p = $"{latest.Year}-{latest.Period:00}";
        var amended = latest.Revision > 1;
        return new(Tax, "Tax", "الضرائب", Money(latest.Payable, currency), drill, true,
            $"VAT return {p}{(amended ? $" (amended, revision {latest.Revision})" : " (filed)")}: output {Money(latest.Output, currency)}, input {Money(latest.Input, currency)}, carried forward {Money(latest.CarriedOut, currency)}",
            $"إقرار القيمة المضافة {p}{(amended ? $" (معدل، النسخة {latest.Revision})" : " (مقدم)")}: المخرجات {Money(latest.Output, currency)}، المدخلات {Money(latest.Input, currency)}، المرحّل {Money(latest.CarriedOut, currency)}");
    }

    /// <summary>
    /// Where the bank reconciliation stands: the latest period end that was signed off, and in the detail how many statements are signed, how many of those were signed with a difference
    /// (and by how much in all) and how many were reopened and not signed again. Dates, counts and amounts only: never who signed or why.
    /// </summary>
    private static DashboardTileDto BankTile(string currency, DashboardInputs i)
    {
        const string drill = "erp-finance/reconciliation";
        var rows = i.BankReconciliations ?? [];
        if (rows.Count == 0) return None(Bank, "Bank reconciliation", "التسوية البنكية", drill, "No signed or reopened bank statement has arrived from Finance yet.", "لم يصل بعد كشف بنكي معتمد أو أعيد فتحه من المالية.");
        var signed = rows.Where(r => r.Signed).ToList();
        var reopened = rows.Count - signed.Count;
        var off = signed.Where(r => r.Difference != 0m).ToList();
        var accounts = signed.Select(r => r.BankAccountCode).Distinct().Count();
        var value = signed.Count == 0 ? "Not signed" : signed.Max(r => r.ToDate).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var detailEn = $"{Count(signed.Count)} statement(s) signed on {Count(accounts)} account(s); {Count(off.Count)} with a difference ({Money(off.Sum(r => Math.Abs(r.Difference)), currency)}); {Count(reopened)} reopened";
        var detailAr = $"{Count(signed.Count)} كشف معتمد على {Count(accounts)} حساب؛ {Count(off.Count)} بفرق ({Money(off.Sum(r => Math.Abs(r.Difference)), currency)})؛ {Count(reopened)} أعيد فتحها";
        return new(Bank, "Bank reconciliation", "التسوية البنكية", signed.Count == 0 ? "Not signed" : value, drill, true, detailEn, detailAr);
    }

    private static DashboardTileDto PipelineTile(string currency, DashboardInputs i)
    {
        const string drill = "erp-crm/opportunities";
        if (i.Opportunities.Count == 0) return None(Pipeline, "Pipeline", "فرص المبيعات", drill, "No opportunity has arrived from CRM yet.", "لم تصل فرص من إدارة العملاء بعد.");
        var open = i.Opportunities.Where(o => o.IsOpen).ToList();
        var mine = open.Where(o => string.Equals(o.Currency, currency, StringComparison.OrdinalIgnoreCase)).ToList();
        var other = open.Count - mine.Count;
        var detailEn = $"Weighted {Money(mine.Sum(o => o.Weighted), currency)}, {Count(mine.Count)} open deal(s)";
        var detailAr = $"موزون {Money(mine.Sum(o => o.Weighted), currency)}، {Count(mine.Count)} صفقة مفتوحة";
        if (other > 0)
        {
            detailEn += $"; {Count(other)} in other currencies left out";
            detailAr += $"؛ {Count(other)} بعملات أخرى مستبعدة";
        }
        return new(Pipeline, "Pipeline", "فرص المبيعات", Money(mine.Sum(o => o.Amount), currency), drill, true, detailEn, detailAr);
    }
}

public sealed record GetDashboardQuery(string Company) : IQuery<Result<DashboardDto>>;

/// <summary>Reads the company's rows and builds the dashboard. The caller needs <c>erp-reporting.read</c> for the company; a tile is then shown only if the caller holds its source module's read permission for the company too.</summary>
public sealed class DashboardService(
    CompanyAccess companies, IReadRepository<BankAccountCopy> banks, IReadRepository<LedgerBalance> balances, IReadRepository<OpenItemRow> items, IReadRepository<SettlementRow> settlements,
    IReadRepository<SaleRow> sales, IReadRepository<DeliveryCostRow> costs, IReadRepository<StockDocumentCopy> stockDocuments, IReadRepository<PayrollCostRow> payroll,
    IReadRepository<OpportunityCopy> opportunities, IReadRepository<DepreciationRow> depreciation, IReadRepository<ExpenseRow> expenses,
    IReadRepository<BudgetPlanRow> plans, IReadRepository<ActualMonth> actualMonths, IReadRepository<AccountTypeCopy> accountTypes, IReadRepository<ProductionOrderRow> production, IReadRepository<ProjectRow> projects, IReadRepository<GroupRunRow> groupRuns, IReadRepository<TaxReturnRow> taxReturns, IReadRepository<BankReconciliationRow> bankReconciliations, TimeProvider clock)
{
    public async Task<Result<DashboardDto>> BuildAsync(string company, CancellationToken ct)
    {
        // The company exists (the copy, else MasterData as the caller) and the caller holds erp-reporting.read for it.
        var found = await companies.RequireAsync(company, ReportingPermissions.Read, ct);
        if (!found.IsSuccess) return found.As<CompanyCopy, DashboardDto>();
        var c = found.Value;
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        var inputs = new DashboardInputs(
            await banks.ListAsync(new BankAccountCopiesOfCompanySpec(c.Code), ct), await balances.ListAsync(new LedgerBalancesOfCompanySpec(c.Code), ct),
            await items.ListAsync(new OpenItemsOfCompanySpec(c.Code), ct), await settlements.ListAsync(new SettlementsOfCompanySpec(c.Code), ct),
            await sales.AnyAsync(new SaleRowsOfCompanySpec(c.Code), ct), await sales.ListAsync(new SaleRowsInPeriodSpec(c.Code, new DateOnly(today.Year, today.Month, 1), today), ct),
            await costs.ListAsync(new DeliveryCostRowsOfCompanySpec(c.Code), ct), await stockDocuments.ListAsync(new StockDocumentValuesOfCompanySpec(c.Code), ct),
            await payroll.ListAsync(new PayrollCostRowsOfCompanyAllSpec(c.Code), ct), await opportunities.ListAsync(new OpportunitiesOfCompanySpec(c.Code), ct),
            await depreciation.ListAsync(new DepreciationRowsOfCompanySpec(c.Code), ct), await expenses.ListAsync(new ExpenseRowsOfCompanySpec(c.Code), ct),
            await plans.ListAsync(new BudgetPlanRowsOfCompanySpec(c.Code), ct), await actualMonths.ListAsync(new ActualMonthsOfCompanySpec(c.Code, today.Year), ct),
            await accountTypes.ListAsync(new AccountTypesOfCompanySpec(c.Code), ct), await production.ListAsync(new ProductionOrdersOfCompanySpec(c.Code), ct), await projects.ListAsync(new ProjectRowsOfCompanySpec(c.Code), ct), await groupRuns.ListAsync(new GroupRunRowsOfCompanySpec(c.Code), ct), await taxReturns.ListAsync(new TaxReturnRowsOfCompanySpec(c.Code), ct), await bankReconciliations.ListAsync(new BankReconciliationRowsOfCompanySpec(c.Code), ct));
        var tiles = new List<DashboardTileDto>();
        foreach (var tile in DashboardTiles.Build(c.Code, c.BaseCurrency, now, inputs))
            if (!DashboardTiles.SourcePermissions.TryGetValue(tile.Code, out var needed) || await companies.HoldsAsync(needed, c.Code, ct)) tiles.Add(tile);
        return new DashboardDto(c.Code, c.NameEn, c.NameAr, c.BaseCurrency, now, tiles);
    }
}

public sealed class GetDashboardHandler(DashboardService dashboard) : IQueryHandler<GetDashboardQuery, Result<DashboardDto>>
{
    public async ValueTask<Result<DashboardDto>> Handle(GetDashboardQuery query, CancellationToken ct) => await dashboard.BuildAsync(query.Company, ct);
}
