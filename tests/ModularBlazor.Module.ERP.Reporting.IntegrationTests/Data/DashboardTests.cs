using System.Text.Json;
using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Security;
using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.Reporting.Core.CashAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PayrollAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PipelineAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.SalesAggregate;
using ModularBlazor.Module.ERP.Reporting.Infrastructure.Data;
using ModularBlazor.Module.ERP.Reporting.UseCases;
using ModularBlazor.Module.ERP.Reporting.UseCases.Companies;
using ModularBlazor.Module.ERP.Reporting.UseCases.Dashboard;
using ModularBlazor.Module.ERP.Reporting.UseCases.Pipeline;
using ModularBlazor.Module.ERP.Reporting.UseCases.Sales;

namespace ModularBlazor.Module.ERP.Reporting.IntegrationTests.Data;

/// <summary>The owner dashboard end to end on PostgreSQL: the stock-value and opportunity handlers through the platform's envelope, then the dashboard query.</summary>
public sealed class DashboardTests(PostgreSqlDatabase database) : IClassFixture<PostgreSqlDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2027, 6, 15, 9, 0, 0, TimeSpan.Zero);
    }

    private sealed class NoCompanies : ICompanyLookup
    {
        public Task<CompanyInfo?> FindAsync(string code, CancellationToken ct) => Task.FromResult<CompanyInfo?>(null);
    }

    private sealed class Access(params string[] scopes) : IAccessScopes
    {
        public string? UserId => "ann";
        public Task<bool> HasPermissionAsync(string permission, CancellationToken ct = default) => Task.FromResult(scopes.Length > 0);
        public Task<bool> HasPermissionAsync(string permission, IReadOnlyCollection<string> resourceScopes, CancellationToken ct = default) =>
            Task.FromResult(scopes.Contains(AccessScope.Tenant) || resourceScopes.Any(scopes.Contains));
        public Task<IReadOnlyList<string>> ScopesAsync(string permission, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(scopes);
        public Task<IReadOnlyCollection<string>> PermissionsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyCollection<string>>([]);
        public Task<bool> UserHasPermissionAsync(string userId, string permission, IReadOnlyCollection<string> resourceScopes, CancellationToken ct = default) => Task.FromResult(true);
    }

    /// <summary>The dashboard service over the real repositories of a context.</summary>
    internal static DashboardService Service(ReportingDbContext context, CompanyAccess access, TimeProvider clock) =>
        new(access, new EfRepository<BankAccountCopy>(context), new EfRepository<LedgerBalance>(context), new EfRepository<OpenItemRow>(context), new EfRepository<SettlementRow>(context),
            new EfRepository<SaleRow>(context), new EfRepository<DeliveryCostRow>(context), new EfRepository<StockDocumentCopy>(context), new EfRepository<PayrollCostRow>(context),
            new EfRepository<OpportunityCopy>(context), new EfRepository<Core.DepreciationAggregate.DepreciationRow>(context), new EfRepository<Core.ExpenseAggregate.ExpenseRow>(context),
            new EfRepository<Core.BudgetAggregate.BudgetPlanRow>(context), new EfRepository<Core.BudgetAggregate.ActualMonth>(context), new EfRepository<Core.BudgetAggregate.AccountTypeCopy>(context), new EfRepository<Core.ProductionAggregate.ProductionOrderRow>(context), new EfRepository<Core.ProjectAggregate.ProjectRow>(context), new EfRepository<Core.GroupRunAggregate.GroupRunRow>(context), new EfRepository<Core.TaxReturnAggregate.TaxReturnRow>(context), new EfRepository<Core.BankReconciliationAggregate.BankReconciliationRow>(context), clock);

    private static DashboardService Service(ReportingDbContext context, IAccessScopes? access = null) =>
        Service(context, new CompanyAccess(new CompanyDirectory(new EfRepository<CompanyCopy>(context), new NoCompanies()), access ?? new Access(AccessScope.Tenant)), new Clock());

    private async Task<ReportingDbContext> TenantAsync(string tenant, params (string Code, string Currency)[] companies)
    {
        var context = database.For(tenant);
        foreach (var (code, currency) in companies.Length == 0 ? [("HQ", "EGP")] : companies)
            context.Add(CompanyCopy.Create(code, "Nile Press", "دار النيل", currency, true, 1));
        await context.SaveChangesAsync(Ct);
        return context;
    }

    private static IntegrationEnvelope Envelope(string type, object data) =>
        new(Guid.NewGuid(), type, "copy", "x", DateTimeOffset.UnixEpoch, "test", "erp", JsonSerializer.SerializeToElement(data, IntegrationEnvelope.JsonOptions));

    private static async Task HearStock(ReportingDbContext context, string number, string kind, params decimal[] values) =>
        await HearStock(context, number, kind, withMoves: true, values);

    private static async Task HearStock(ReportingDbContext context, string number, string kind, bool withMoves, params decimal[] values)
    {
        // The real event carries more than the module reads; what it reads is the document's header and the moves' values.
        var data = withMoves
            ? (object)new { companyCode = "HQ", kind, number, date = "2027-06-01", warehouseCode = "MAIN", moves = values.Select((v, i) => new { lineNumber = i + 1, itemCode = "PAPER", value = v, quantity = 1 }).ToArray() }
            : new { companyCode = "HQ", kind, number, date = "2027-06-01" };
        await new StockPostedHandler(new EfRepository<StockDocumentCopy>(context)).HandleAsync(Envelope(ReportingEvents.StockPosted, data), Ct);
        await context.SaveChangesAsync(Ct);
    }

    private static async Task HearOpportunity(ReportingDbContext context, Guid key, string stage, decimal amount, decimal weighted, int version, string currency = "EGP", string company = "HQ")
    {
        var data = new OpportunityChanged(key, company, currency, amount, weighted, stage, version);
        await new OpportunityChangedHandler(new EfRepository<OpportunityCopy>(context)).HandleAsync(Envelope(ReportingEvents.OpportunityChanged, data), Ct);
        await context.SaveChangesAsync(Ct);
    }

    private static async Task HearDepreciation(ReportingDbContext context, int month, int version, params (string Class, decimal Amount)[] classes)
    {
        var data = new { companyCode = "HQ", year = 2027, month, currency = "EGP", entryNumber = "JV-" + version, version, total = classes.Sum(c => c.Amount),
            classes = classes.Select(c => new { classCode = c.Class, assets = 1, amount = c.Amount }).ToArray() };
        await new UseCases.Depreciation.DepreciationPostedHandler(new EfRepository<Core.DepreciationAggregate.DepreciationRow>(context))
            .HandleAsync(Envelope(ReportingEvents.DepreciationPosted, data), Ct);
        await context.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task DepreciationTakesANewerSendInPlaceIgnoresAnOlderOneAndZeroesAClassTheSendLeavesOut()
    {
        await using var context = await TenantAsync("dash-dep1");

        await HearDepreciation(context, 5, 1, ("VEH", 1000m), ("IT", 500m));
        await HearDepreciation(context, 5, 1, ("VEH", 9999m));            // the same send again: nothing changes
        await HearDepreciation(context, 4, 1, ("VEH", 1000m));
        await HearDepreciation(context, 5, 2, ("VEH", 1200m));            // a newer send of May without IT

        await using var read = database.For("dash-dep1");
        (await read.DepreciationRows.OrderBy(r => r.Month).ThenBy(r => r.ClassCode).Select(r => new { r.Month, r.ClassCode, r.Amount }).ToListAsync(Ct))
            .Select(r => (r.Month, r.ClassCode, r.Amount)).ShouldBe([(4, "VEH", 1000m), (5, "IT", 0m), (5, "VEH", 1200m)]);
        var tile = (await Service(read).BuildAsync("HQ", Ct)).Value.Tiles.Single(t => t.Code == DashboardTiles.Depreciation);
        (tile.HasData, tile.Value).ShouldBe((true, "1,200.00 EGP"));
        tile.DetailEn.ShouldBe("2027-05, 1 class(es); 2027 to date 2,200.00 EGP");
    }

    private static async Task HearBudget(ReportingDbContext context, int budget, int version, string status, decimal expensePerMonth)
    {
        var data = new { companyCode = "HQ", budgetId = budget, year = 2027, name = "Original", status, currency = "EGP", version,
            revenueMonths = Enumerable.Repeat(1000m, 12).ToArray(), expenseMonths = Enumerable.Repeat(expensePerMonth, 12).ToArray() };
        await new UseCases.Budgets.BudgetStatusChangedHandler(new EfRepository<Core.BudgetAggregate.BudgetPlanRow>(context)).HandleAsync(Envelope(ReportingEvents.BudgetStatusChanged, data), Ct);
        await context.SaveChangesAsync(Ct);
    }

    private static async Task HearEntry(ReportingDbContext context, string number, string date, params (string Account, decimal Debit, decimal Credit)[] lines)
    {
        var data = new { companyCode = "HQ", number, date, lines = lines.Select(l => new { account = l.Account, debit = l.Debit, credit = l.Credit }).ToArray() };
        await new UseCases.Budgets.ActualEntryPostedHandler(new EfRepository<Core.BudgetAggregate.ActualEntryMark>(context), new EfRepository<Core.BudgetAggregate.ActualMonth>(context))
            .HandleAsync(Envelope(ReportingEvents.JournalPosted, data), Ct);
        await context.SaveChangesAsync(Ct);
    }

    private static async Task HearAccount(ReportingDbContext context, string code, string type, int version)
    {
        var data = new { companyCode = "HQ", code, type, removed = false, version };
        await new UseCases.Budgets.AccountTypeChangedHandler(new EfRepository<Core.BudgetAggregate.AccountTypeCopy>(context)).HandleAsync(Envelope(ReportingEvents.AccountChanged, data), Ct);
        await context.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task TheBudgetTileIsTheExpenseSpentSoFarOverTheApprovedPlanAndCountsEachEntryAndSendOnce()
    {
        await using var context = await TenantAsync("dash-bud1");
        await HearAccount(context, "5101", "Expense", 1);
        await HearAccount(context, "4101", "Revenue", 1);
        await HearBudget(context, 3, 1, "submitted", 100m);
        await HearBudget(context, 3, 2, "approved", 100m);   // plan 100 a month: 600 through June
        await HearBudget(context, 3, 1, "draft", 9999m);     // an older send, late: nothing changes
        await HearEntry(context, "JV-1", "2027-01-20", ("5101", 300m, 0m), ("4101", 0m, 5000m));
        await HearEntry(context, "JV-1", "2027-01-20", ("5101", 300m, 0m));              // the same entry again: counts once
        await HearEntry(context, "JV-2", "2027-06-02", ("5101", 200m, 50m));             // 150 net in June
        await HearEntry(context, "JV-3", "2027-07-01", ("5101", 9000m, 0m));            // after this month: left out
        await HearEntry(context, "JV-4", "2026-12-31", ("5101", 9000m, 0m));            // last year: left out

        await using var read = database.For("dash-bud1");
        (await read.BudgetPlanRows.CountAsync(Ct)).ShouldBe(12);
        (await read.BudgetPlanRows.Select(r => r.Status).Distinct().ToListAsync(Ct)).ShouldBe(["approved"]);
        var tile = (await Service(read).BuildAsync("HQ", Ct)).Value.Tiles.Single(t => t.Code == DashboardTiles.Budget);
        (tile.HasData, tile.Value).ShouldBe((true, "75.0%"));
        tile.DetailEn.ShouldBe("Original: 450.00 EGP of 600.00 EGP through month 6");
    }

    [Fact]
    public async Task ABudgetThatIsReopenedNoLongerCounts()
    {
        await using var context = await TenantAsync("dash-bud2");
        await HearBudget(context, 4, 2, "approved", 100m);
        await HearBudget(context, 4, 3, "draft", 100m);  // reopened

        await using var read = database.For("dash-bud2");
        var tile = (await Service(read).BuildAsync("HQ", Ct)).Value.Tiles.Single(t => t.Code == DashboardTiles.Budget);
        (tile.HasData, tile.Value).ShouldBe((false, "-"));
    }

    private static async Task HearClaim(ReportingDbContext context, int claim, int version, params (string Category, decimal Amount)[] categories)
    {
        var data = new { companyCode = "HQ", claimId = claim, number = $"EX-{claim:000000}", date = "2027-03-10", currency = "EGP", entryNumber = "JV-" + version, version, total = categories.Sum(c => c.Amount),
            categories = categories.Select(c => new { categoryCode = c.Category, amount = c.Amount }).ToArray() };
        await new UseCases.Expenses.ClaimPostedHandler(new EfRepository<Core.ExpenseAggregate.ExpenseRow>(context)).HandleAsync(Envelope(ReportingEvents.ClaimPosted, data), Ct);
        await context.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task ExpensesTakeANewerSendInPlaceIgnoreAnOlderOneAndZeroeACategoryTheSendLeavesOut()
    {
        await using var context = await TenantAsync("dash-exp1");

        await HearClaim(context, 7, 1, ("TRAVEL", 100m), ("MEALS", 60m));
        await HearClaim(context, 7, 1, ("TRAVEL", 9999m));            // the same send again: nothing changes
        await HearClaim(context, 8, 1, ("TRAVEL", 40m));
        await HearClaim(context, 7, 2, ("TRAVEL", 120m));             // a newer send of claim 7 without MEALS

        await using var read = database.For("dash-exp1");
        (await read.ExpenseRows.OrderBy(r => r.ClaimId).ThenBy(r => r.CategoryCode).Select(r => new { r.ClaimId, r.CategoryCode, r.Amount }).ToListAsync(Ct))
            .Select(r => (r.ClaimId, r.CategoryCode, r.Amount)).ShouldBe([(7, "MEALS", 0m), (7, "TRAVEL", 120m), (8, "TRAVEL", 40m)]);
        var tile = (await Service(read).BuildAsync("HQ", Ct)).Value.Tiles.Single(t => t.Code == DashboardTiles.Expenses);
        (tile.HasData, tile.Value).ShouldBe((true, "160.00 EGP"));
        tile.DetailEn.ShouldBe("2027-03, 2 claim(s); 2027 to date 160.00 EGP");
    }

    [Fact]
    public async Task ADocumentsValueIsTheSumOfItsSignedMovesAndAReversalTakesItBack()
    {
        await using var context = await TenantAsync("dash-stock1");

        await HearStock(context, "REC-1", "Receipt", 600m, 400m);
        await HearStock(context, "REV-1", "Receipt", -1000m); // the reversal of REC-1 carries the opposite signs
        await HearStock(context, "TRF-1", "Transfer", -250m, 250m); // a transfer is worth nothing net

        await using var read = database.For("dash-stock1");
        (await read.StockDocuments.OrderBy(d => d.Number).Select(d => new { d.Number, d.Value, d.ValueKnown }).ToListAsync(Ct))
            .Select(d => (d.Number, d.Value, d.ValueKnown)).ShouldBe([("REC-1", 1000m, true), ("REV-1", -1000m, true), ("TRF-1", 0m, true)]);
        var tile = (await Service(read).BuildAsync("HQ", Ct)).Value.Tiles.Single(t => t.Code == DashboardTiles.Stock);
        (tile.HasData, tile.Value).ShouldBe((true, "0.00 EGP"));
    }

    [Fact]
    public async Task ADocumentHeldBeforeTheValueWasKeptIsFilledByARepeatOfItsEventAndANewValueNeverChangesAKnownOne()
    {
        await using var context = await TenantAsync("dash-stock2");
        context.Add(StockDocumentCopy.Create("HQ", "OLD-1", "Receipt", new DateOnly(2027, 5, 1))); // as a row from before the migration
        await context.SaveChangesAsync(Ct);

        await HearStock(context, "OLD-1", "Receipt", withMoves: false); // an event without moves cannot fill it
        (await context.StockDocuments.SingleAsync(Ct)).ValueKnown.ShouldBeFalse();
        await HearStock(context, "OLD-1", "Receipt", 300m);
        await HearStock(context, "OLD-1", "Receipt", 999m); // a repeat of a known document

        await using var read = database.For("dash-stock2");
        var document = await read.StockDocuments.SingleAsync(Ct);
        (document.Value, document.ValueKnown, document.Date).ShouldBe((300m, true, new DateOnly(2027, 5, 1))); // the date is not rewritten either
    }

    [Fact]
    public async Task AnOpportunityTakesOnlyANewerVersionWhateverTheArrivalOrder()
    {
        await using var context = await TenantAsync("dash-opp1");
        var key = Guid.NewGuid();

        await HearOpportunity(context, key, "open", 1000m, 250m, 2);
        await HearOpportunity(context, key, "open", 5m, 5m, 1); // older, arrives late
        await HearOpportunity(context, key, "open", 5m, 5m, 2); // a repeat
        (await context.Opportunities.SingleAsync(Ct)).Amount.ShouldBe(1000m);
        await HearOpportunity(context, key, "won", 1200m, 1200m, 3);

        await using var read = database.For("dash-opp1");
        var copy = await read.Opportunities.SingleAsync(Ct);
        (copy.CompanyCode, copy.StageKind, copy.Amount, copy.Weighted, copy.SourceVersion, copy.IsOpen).ShouldBe(("HQ", "won", 1200m, 1200m, 3, false));
    }

    [Fact]
    public async Task TheDashboardShowsTheSevenFiguresFromTheCopiesAndNoDepreciationYet()
    {
        await using var context = await TenantAsync("dash-all");
        context.Add(BankAccountCopy.Create("HQ", "B1", "Bank", "بنك", "1102", true, 1));
        context.Add(LedgerBalance.Create("HQ", "1102", 10400m, 0m));
        context.Add(OpenItemRow.Create("HQ", "invoice", "INV-1", "C1", "Delta", "دلتا", new DateOnly(2027, 6, 1), 1140m, "EGP", null));
        context.Add(OpenItemRow.Create("HQ", "bill", "BILL-1", "S1", "Supplier", "مورد", new DateOnly(2027, 6, 30), 912m, "EGP", null));
        context.Add(SettlementRow.Create("HQ", "RCT-1", OpenSides.Sales, "INV-1", 400m));
        context.Add(SaleRow.Create("HQ", "invoice", "INV-1", 1, new DateOnly(2027, 6, 2), "C1", "Delta", "دلتا", "EGP", "PAPER", 3, 300m));
        context.Add(SaleRow.Create("HQ", "invoice", "INV-0", 1, new DateOnly(2027, 5, 20), "C1", "Delta", "دلتا", "EGP", "PAPER", 9, 900m)); // last month: not in this month's figure
        context.Add(PayrollCostRow.Create("HQ", 2027, 5, "", null, "EGP", 1, 6000m, 1125m, 660m, 1009.67m, 0m, 4330.33m, 1));
        await context.SaveChangesAsync(Ct);
        await HearStock(context, "REC-1", "Receipt", 1000m);
        await HearOpportunity(context, Guid.NewGuid(), "open", 10000m, 2500m, 1);
        await HearOpportunity(context, Guid.NewGuid(), "won", 7000m, 7000m, 1);

        var dashboard = (await Service(context).BuildAsync("hq", Ct)).Value;

        dashboard.Tiles.Select(t => (t.Code, t.HasData, t.Value)).ShouldBe(
        [
            ("cash", true, "10,400.00 EGP"), ("receivables", true, "740.00 EGP"), ("payables", true, "912.00 EGP"), ("sales", true, "300.00 EGP"), ("stock", true, "1,000.00 EGP"),
            ("payroll", true, "7,125.00 EGP"), ("pipeline", true, "10,000.00 EGP"), ("depreciation", false, "-"), ("expenses", false, "-"), ("budget", false, "-"), ("production", false, "-"), ("projects", false, "-"), ("group", false, "-"), ("tax", false, "-"), ("bank", false, "-")
        ]);
        dashboard.Tiles.Single(t => t.Code == "receivables").DetailEn.ShouldBe("Overdue 740.00 EGP");
        dashboard.Tiles.Single(t => t.Code == "pipeline").DetailEn.ShouldBe("Weighted 2,500.00 EGP, 1 open deal(s)");
        dashboard.GeneratedAt.ShouldBe(new DateTimeOffset(2027, 6, 15, 9, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task AnotherCompanysRowsAreNotInTheFigures()
    {
        await using var context = await TenantAsync("dash-two", ("HQ", "EGP"), ("BR", "EGP"));
        await HearStock(context, "REC-1", "Receipt", 1000m);
        await HearOpportunity(context, Guid.NewGuid(), "open", 10000m, 2500m, 1, company: "BR");

        var dashboard = (await Service(context).BuildAsync("BR", Ct)).Value;

        dashboard.Tiles.Single(t => t.Code == "stock").HasData.ShouldBeFalse();
        dashboard.Tiles.Single(t => t.Code == "pipeline").Value.ShouldBe("10,000.00 EGP");
    }

    [Fact]
    public async Task AUserWithAGrantForOneCompanyOnlyIsRefusedTheOtherAndAnUnknownCompanyIsNotFound()
    {
        await using var context = await TenantAsync("dash-access", ("HQ", "EGP"), ("BR", "EGP"));
        var access = new Access("company:HQ");

        (await Service(context, access).BuildAsync("HQ", Ct)).IsSuccess.ShouldBeTrue();
        (await Service(context, access).BuildAsync("BR", Ct)).Status.ShouldBe(ResultStatus.Forbidden);
        (await Service(context, new Access()).BuildAsync("HQ", Ct)).Status.ShouldBe(ResultStatus.Forbidden);
        (await Service(context).BuildAsync("NOPE", Ct)).Status.ShouldBe(ResultStatus.NotFound);
    }

    private static async Task HearOrder(ReportingDbContext context, string number, string status, int version, decimal materials = 0m, decimal operations = 0m, string? completedOn = null)
    {
        var data = new { companyCode = "HQ", orderId = 1, number, itemCode = "BOOK", quantity = 100, status, receivedQuantity = 0, issuedMaterials = materials, actualOperations = operations, currency = "EGP",
            plannedStart = "2027-06-01", completedOn, version };
        await new UseCases.Production.OrderChangedHandler(new EfRepository<Core.ProductionAggregate.ProductionOrderRow>(context)).HandleAsync(Envelope(ReportingEvents.OrderChanged, data), Ct);
        await context.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task TheProductionTileTakesANewerSendOfAnOrderInPlaceAndIgnoresAnOlderOne()
    {
        await using var context = await TenantAsync("dash-prod1");

        await HearOrder(context, "WO-2027-000001", "released", 1);
        await HearOrder(context, "WO-2027-000002", "in-progress", 3, materials: 300m);
        await HearOrder(context, "WO-2027-000001", "in-progress", 2, materials: 100m);
        await HearOrder(context, "WO-2027-000001", "released", 1);                 // an older send, late: nothing changes
        await HearOrder(context, "WO-2027-000002", "completed", 4, 650m, 200m, "2027-06-01");

        await using var read = database.For("dash-prod1");
        (await read.ProductionOrders.CountAsync(Ct)).ShouldBe(2);
        var tile = (await Service(read).BuildAsync("HQ", Ct)).Value.Tiles.Single(t => t.Code == DashboardTiles.Production);
        (tile.HasData, tile.Value).ShouldBe((true, "1"));
        tile.DetailEn.ShouldBe("1 in progress, 0 released; 1 completed this month, cost 850.00 EGP");
    }

    private static async Task HearProject(ReportingDbContext context, string code, string status, long version, params object[] months)
    {
        var data = new { companyCode = "HQ", projectCode = code, nameEn = "Website", nameAr = "موقع", status, billingType = "time-and-materials", currency = "EGP", version, months };
        await new UseCases.ProjectTile.ProjectChangedHandler(new EfRepository<Core.ProjectAggregate.ProjectRow>(context)).HandleAsync(Envelope(ReportingEvents.ProjectChanged, data), Ct);
        await context.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task TheProjectsTileKeepsTheNewestSendOfAProjectWithItsMonthsAndIgnoresAnOlderOne()
    {
        await using var context = await TenantAsync("dash-proj1");

        await HearProject(context, "WEB", "draft", 100);
        await HearProject(context, "web", "active", 300, new { year = 2027, month = 6, cost = 1300m, billed = 1200m });
        await HearProject(context, "WEB", "draft", 200);                                   // an older send, late: nothing changes
        await HearProject(context, "APP", "completed", 150, new { year = 2027, month = 6, cost = 200m, billed = 900m }, new { year = 2027, month = 5, cost = 1m, billed = 1m });

        await using var read = database.For("dash-proj1");
        (await read.Projects.CountAsync(Ct)).ShouldBe(2);
        var tile = (await Service(read).BuildAsync("HQ", Ct)).Value.Tiles.Single(t => t.Code == DashboardTiles.Projects);
        (tile.HasData, tile.Value).ShouldBe((true, "1"));
        tile.DetailEn.ShouldBe("1 active; this month billed 2,100.00 EGP, cost 1,500.00 EGP, margin 600.00 EGP");
    }

    private static async Task HearRun(ReportingDbContext context, string group, string parent, int month, string status, decimal profit, long version)
    {
        var data = new { groupCode = group, parentCompany = parent, currency = "USD", year = 2027, month, status, revenue = profit + 100m, expenses = 100m, profit, version };
        await new UseCases.GroupTile.RunChangedHandler(new EfRepository<Core.GroupRunAggregate.GroupRunRow>(context)).HandleAsync(Envelope(ReportingEvents.GroupRunChanged, data), Ct);
        await context.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task TheGroupTileIsOnTheParentCompanysDashboardOnlyAndFollowsTheNewestRunEvent()
    {
        await using var context = await TenantAsync("dash-group1");

        await HearRun(context, "nile", "hq", 5, "final", 800m, 300);
        await HearRun(context, "NILE", "HQ", 5, "reopened", 0m, 200);                       // older: ignored
        await HearRun(context, "NILE", "BR", 5, "final", 5m, 300);                           // another parent company

        await using var read = database.For("dash-group1");
        (await read.GroupRuns.CountAsync(Ct)).ShouldBe(2);
        var tile = (await Service(read).BuildAsync("HQ", Ct)).Value.Tiles.Single(t => t.Code == DashboardTiles.Group);
        (tile.HasData, tile.Value).ShouldBe((true, "800.00 USD"));

        await HearRun(context, "NILE", "HQ", 5, "reopened", 0m, 400);                       // reopened later: the tile goes quiet
        await using var again = database.For("dash-group1");
        (await Service(again).BuildAsync("HQ", Ct)).Value.Tiles.Single(t => t.Code == DashboardTiles.Group).HasData.ShouldBeFalse();
    }

    private static async Task HearFiled(ReportingDbContext context, string company, int period, int revision, decimal payable, long version)
    {
        var data = new { companyCode = company, year = 2027, period, frequency = "monthly", start = "2027-03-01", end = "2027-03-31", revision, status = revision == 1 ? "filed" : "amended", output = 126m, input = 70m, payable, carriedOut = 0m, version };
        await new UseCases.TaxTile.ReturnFiledHandler(new EfRepository<Core.TaxReturnAggregate.TaxReturnRow>(context)).HandleAsync(Envelope(ReportingEvents.TaxReturnFiled, data), Ct);
        await context.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task TheTaxTileIsOnThatCompanysDashboardOnlyAndFollowsTheNewestFilingEvent()
    {
        await using var context = await TenantAsync("dash-tax1");

        await HearFiled(context, "hq", 3, 1, 56m, 300);
        await HearFiled(context, "HQ", 3, 2, 70m, 400);                    // an amendment: replaces it
        await HearFiled(context, "HQ", 3, 1, 56m, 300);                    // the first again (a replay): ignored
        await HearFiled(context, "BR", 3, 1, 5m, 300);                     // another company

        await using var read = database.For("dash-tax1");
        (await read.TaxReturns.CountAsync(Ct)).ShouldBe(2);
        var tile = (await Service(read).BuildAsync("HQ", Ct)).Value.Tiles.Single(t => t.Code == DashboardTiles.Tax);
        (tile.HasData, tile.Value).ShouldBe((true, "70.00 EGP"));
        tile.DetailEn.ShouldContain("amended, revision 2");
    }

    private static async Task HearReconciled(ReportingDbContext context, string company, int statement, bool signed, int version, decimal difference = 0m)
    {
        var data = new { companyCode = company, bankAccountCode = "CIB", statementId = statement, fromDate = "2027-03-01", toDate = "2027-03-31", openingBalance = 0m, closingBalance = 100m, difference, signed, by = "mona", at = "2027-04-02T10:00:00+00:00", reason = (string?)null, version };
        await new UseCases.BankTile.BankReconciledHandler(new EfRepository<Core.BankReconciliationAggregate.BankReconciliationRow>(context)).HandleAsync(Envelope(ReportingEvents.BankReconciled, data), Ct);
        await context.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task TheBankTileIsOnThatCompanysDashboardOnlyAndFollowsTheNewestReconciliationEvent()
    {
        await using var context = await TenantAsync("dash-bank1");

        await HearReconciled(context, "hq", 7, true, 3);
        await HearReconciled(context, "HQ", 7, false, 4);                  // reopened: replaces it
        await HearReconciled(context, "HQ", 7, true, 3);                   // the signed one again (a replay): ignored
        await HearReconciled(context, "HQ", 8, true, 2, -4m);
        await HearReconciled(context, "BR", 7, true, 3);                   // another company

        await using var read = database.For("dash-bank1");
        (await read.BankReconciliations.CountAsync(Ct)).ShouldBe(3);
        var tile = (await Service(read).BuildAsync("HQ", Ct)).Value.Tiles.Single(t => t.Code == DashboardTiles.Bank);
        (tile.HasData, tile.Value).ShouldBe((true, "2027-03-31"));
        tile.DetailEn.ShouldBe("1 statement(s) signed on 1 account(s); 1 with a difference (4.00 EGP); 1 reopened");
    }
}
