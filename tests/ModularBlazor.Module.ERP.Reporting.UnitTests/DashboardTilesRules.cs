using ModularBlazor.Module.ERP.Reporting.Core.CashAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PayrollAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PipelineAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.SalesAggregate;
using ModularBlazor.Module.ERP.Reporting.UseCases.Dashboard;

namespace ModularBlazor.Module.ERP.Reporting.UnitTests;

/// <summary>The dashboard's eight tiles from rows in memory: the figures, the "no data yet" state, other currencies, and the copies' version and value rules.</summary>
public sealed class DashboardTilesRules
{
    private static readonly DateTimeOffset Now = new(2027, 6, 15, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2027, 6, 15);

    private static DashboardInputs Inputs(
        IEnumerable<BankAccountCopy>? banks = null, IEnumerable<LedgerBalance>? balances = null, IEnumerable<OpenItemRow>? items = null, IEnumerable<SettlementRow>? settlements = null,
        bool anySales = false, IEnumerable<SaleRow>? monthSales = null, IEnumerable<DeliveryCostRow>? costs = null, IEnumerable<StockDocumentCopy>? stock = null,
        IEnumerable<PayrollCostRow>? payroll = null, IEnumerable<OpportunityCopy>? opportunities = null, IEnumerable<Core.DepreciationAggregate.DepreciationRow>? depreciation = null,
        IEnumerable<Core.ExpenseAggregate.ExpenseRow>? expenses = null,
        IEnumerable<Core.BudgetAggregate.BudgetPlanRow>? plans = null, IEnumerable<Core.BudgetAggregate.ActualMonth>? actuals = null, IEnumerable<Core.BudgetAggregate.AccountTypeCopy>? types = null, IEnumerable<Core.ProductionAggregate.ProductionOrderRow>? production = null, IEnumerable<Core.ProjectAggregate.ProjectRow>? projects = null, IEnumerable<Core.GroupRunAggregate.GroupRunRow>? groupRuns = null, IEnumerable<Core.TaxReturnAggregate.TaxReturnRow>? taxReturns = null, IEnumerable<Core.BankReconciliationAggregate.BankReconciliationRow>? bankReconciliations = null) =>
        new([.. banks ?? []], [.. balances ?? []], [.. items ?? []], [.. settlements ?? []], anySales, [.. monthSales ?? []], [.. costs ?? []], [.. stock ?? []], [.. payroll ?? []], [.. opportunities ?? []], [.. depreciation ?? []], [.. expenses ?? []], [.. plans ?? []], [.. actuals ?? []], [.. types ?? []], [.. production ?? []], [.. projects ?? []], [.. groupRuns ?? []], [.. taxReturns ?? []], [.. bankReconciliations ?? []]);

    private static DashboardTileDto Tile(DashboardInputs i, string code) => DashboardTiles.Build("HQ", "EGP", Now, i).Single(t => t.Code == code);

    private static OpenItemRow Item(string kind, string number, DateOnly due, decimal gross, string currency = "EGP", string? original = null) =>
        OpenItemRow.Create("HQ", kind, number, "P1", "Party", "طرف", due, gross, currency, original);

    [Fact]
    public void WithNothingReceivedEveryTileSaysNoDataYetAndNotZero()
    {
        var tiles = DashboardTiles.Build("HQ", "EGP", Now, Inputs());

        tiles.Select(t => t.Code).ShouldBe(DashboardTiles.Codes);
        tiles.ShouldAllBe(t => !t.HasData && t.Value == "-" && t.DetailEn != null && t.DetailAr != null);
    }

    [Fact]
    public void EveryTileDrillsToTheScreenItComesFrom()
    {
        var tiles = DashboardTiles.Build("HQ", "EGP", Now, Inputs());

        tiles.ToDictionary(t => t.Code, t => t.DrillTo).ShouldBe(new Dictionary<string, string?>
        {
            ["cash"] = "erp-reporting/cash-flow", ["receivables"] = "erp-finance/ageing", ["payables"] = "erp-finance/ageing", ["sales"] = "erp-reporting/sales",
            ["stock"] = "erp-inventory/stock-value", ["payroll"] = "erp-reporting/payroll-cost", ["pipeline"] = "erp-crm/opportunities", ["depreciation"] = "erp-fixedassets/reports", ["expenses"] = "erp-expenses/reports", ["budget"] = "erp-budgeting/budgets", ["production"] = "erp-manufacturing/reports", ["projects"] = "erp-projects/reports", ["group"] = "erp-consolidation/runs", ["tax"] = "erp-tax/returns", ["bank"] = "erp-finance/reconciliation"
        });
    }

    private static Core.DepreciationAggregate.DepreciationRow Dep(int year, int month, string cls, decimal amount, string currency = "EGP") =>
        Core.DepreciationAggregate.DepreciationRow.Create("HQ", year, month, cls, currency, 1, amount, "JV-1", 1);

    [Fact]
    public void DepreciationIsTheLatestBookedMonthWithTheYearToDate()
    {
        var tile = Tile(Inputs(depreciation: [Dep(2027, 1, "VEH", 1000m), Dep(2027, 1, "IT", 1000m), Dep(2027, 5, "VEH", 1000m), Dep(2027, 5, "IT", 500m), Dep(2026, 12, "VEH", 700m)]), "depreciation");

        (tile.HasData, tile.Value).ShouldBe((true, "1,500.00 EGP"));
        tile.DetailEn.ShouldBe("2027-05, 2 class(es); 2027 to date 3,500.00 EGP");
        tile.DetailAr.ShouldNotBeNull().ShouldContain("2027-05");
    }

    [Fact]
    public void DepreciationLeavesOutAnotherCurrencyAndAMonthSetToZero()
    {
        var tile = Tile(Inputs(depreciation: [Dep(2027, 4, "VEH", 1000m), Dep(2027, 5, "VEH", 0m), Dep(2027, 6, "VEH", 9000m, "USD")]), "depreciation");

        (tile.HasData, tile.Value).ShouldBe((true, "1,000.00 EGP"));
        tile.DetailEn.ShouldStartWith("2027-04");
    }

    [Fact]
    public void CashIsTheForecastsOpeningBalanceOfTheActiveBankAccounts()
    {
        var tile = Tile(Inputs(
            banks: [BankAccountCopy.Create("HQ", "B1", "Bank", "بنك", "1102", true, 1), BankAccountCopy.Create("HQ", "B2", "Old", "قديم", "1103", false, 1)],
            balances: [LedgerBalance.Create("HQ", "1102", 12000m, 1600m), LedgerBalance.Create("HQ", "1103", 500m, 0m)]), "cash");

        (tile.HasData, tile.Value).ShouldBe((true, "10,400.00 EGP"));
        tile.DetailEn.ShouldBe("Bank balance of 1 account(s)");
    }

    [Fact]
    public void CashIsZeroNotNoDataWhenABankAccountIsKnownButEmpty()
    {
        var tile = Tile(Inputs(banks: [BankAccountCopy.Create("HQ", "B1", "Bank", "بنك", "1102", true, 1)]), "cash");

        (tile.HasData, tile.Value).ShouldBe((true, "0.00 EGP"));
    }

    [Fact]
    public void ReceivablesAreWhatIsLeftOfInvoicesAndTheOverduePartIsShown()
    {
        var tile = Tile(Inputs(
            items: [Item("invoice", "INV-1", new DateOnly(2027, 6, 1), 1140m), Item("invoice", "INV-2", new DateOnly(2027, 7, 1), 570m), Item("credit-note", "CN-1", new DateOnly(2027, 6, 5), 70m, original: "INV-2"),
                Item("bill", "BILL-1", new DateOnly(2027, 6, 1), 900m)],
            settlements: [SettlementRow.Create("HQ", "RCT-1", OpenSides.Sales, "INV-1", 400m)]), "receivables");

        // INV-1: 1140 - 400 = 740 (overdue); INV-2: 570 - 70 = 500 (not due yet). The bill is on the other side.
        (tile.HasData, tile.Value, tile.DetailEn).ShouldBe((true, "1,240.00 EGP", "Overdue 740.00 EGP"));
    }

    [Fact]
    public void PayablesUseTheSameMathsOnTheBillSideAndCountOtherCurrenciesLeftOut()
    {
        var tile = Tile(Inputs(items: [Item("bill", "BILL-1", new DateOnly(2027, 6, 20), 912m), Item("bill", "BILL-2", new DateOnly(2027, 6, 20), 100m, "USD"), Item("invoice", "INV-1", new DateOnly(2027, 6, 1), 50m)]), "payables");

        (tile.Value, tile.DetailEn).ShouldBe(("912.00 EGP", "Overdue 0.00 EGP; 1 document(s) in other currencies left out"));
    }

    [Fact]
    public void ReceivablesSayNoDataYetUntilAnInvoiceHasArrivedEvenIfBillsHave()
    {
        var tile = Tile(Inputs(items: [Item("bill", "BILL-1", new DateOnly(2027, 6, 20), 912m)]), "receivables");

        (tile.HasData, tile.Value).ShouldBe((false, "-"));
    }

    [Fact]
    public void SalesThisMonthAreRevenueAndMarginOfTheMonthToDate()
    {
        var sales = new[]
        {
            SaleRow.Create("HQ", "invoice", "INV-1", 1, new DateOnly(2027, 6, 3), "C1", "Delta", "دلتا", "EGP", "PAPER", 3, 300m),
            SaleRow.Create("HQ", "invoice", "INV-2", 1, new DateOnly(2027, 6, 9), "C2", "Nile", "النيل", "EGP", "PAPER", 1, 100m)
        };
        var tile = Tile(Inputs(anySales: true, monthSales: sales, costs: [DeliveryCostRow.Create("HQ", "DEL-1", 1, "SO-1", "PAPER", 3m, 26m, null)],
            stock: [StockDocumentCopy.Create("HQ", "DEL-1", "Issue", new DateOnly(2027, 6, 4))]), "sales");

        (tile.HasData, tile.Value, tile.DetailEn).ShouldBe((true, "400.00 EGP", "Margin 322.00 EGP (80.5%)"));
    }

    [Fact]
    public void SalesAreZeroNotNoDataWhenSalesExistButNoneThisMonth()
    {
        var tile = Tile(Inputs(anySales: true), "sales");

        (tile.HasData, tile.Value, tile.DetailEn).ShouldBe((true, "0.00 EGP", "Margin 0.00 EGP"));
    }

    [Fact]
    public void StockValueAddsTheKnownValuesAndSaysHowManyDocumentsHaveNone()
    {
        var tile = Tile(Inputs(stock:
        [
            StockDocumentCopy.Create("HQ", "R-1", "Receipt", new DateOnly(2027, 6, 1), 1000m), StockDocumentCopy.Create("HQ", "I-1", "Issue", new DateOnly(2027, 6, 2), -300m),
            StockDocumentCopy.Create("HQ", "OLD-1", "Receipt", new DateOnly(2027, 5, 1))
        ]), "stock");

        (tile.HasData, tile.Value, tile.DetailEn).ShouldBe((true, "700.00 EGP", "2 stock document(s); 1 without a value yet"));
    }

    [Fact]
    public void StockValueSaysNoDataYetWhenNoDocumentHasAValue()
    {
        var tile = Tile(Inputs(stock: [StockDocumentCopy.Create("HQ", "OLD-1", "Receipt", new DateOnly(2027, 5, 1))]), "stock");

        (tile.HasData, tile.Value).ShouldBe((false, "-"));
    }

    [Fact]
    public void ADocumentHeldWithoutAValueTakesOneOnceAndNeverChangesIt()
    {
        var document = StockDocumentCopy.Create("HQ", "R-1", "Receipt", new DateOnly(2027, 6, 1));

        document.TakeValue(250m).ShouldBeTrue();
        document.TakeValue(999m).ShouldBeFalse();

        (document.Value, document.ValueKnown).ShouldBe((250m, true));
    }

    [Fact]
    public void PayrollCostIsTheLatestMonthsGrossPlusEmployerInsuranceWithItsMonthAndHeadcount()
    {
        PayrollCostRow Row(int month, int headcount, decimal gross, decimal employer, string currency = "EGP") =>
            PayrollCostRow.Create("HQ", 2027, month, "", null, currency, headcount, gross, employer, 0m, 0m, 0m, 0m, 1);

        var tile = Tile(Inputs(payroll: [Row(4, 2, 8000m, 1500m), Row(5, 3, 10000m, 1875m), Row(6, 3, 99999m, 1m, "USD")]), "payroll");

        (tile.HasData, tile.Value, tile.DetailEn).ShouldBe((true, "11,875.00 EGP", "2027-05, 3 employee(s)"));
    }

    [Fact]
    public void PayrollCostSaysNoDataYetWhenOnlyOtherCurrencyOrEmptyMonthsExist()
    {
        var tile = Tile(Inputs(payroll:
        [
            PayrollCostRow.Create("HQ", 2027, 5, "", null, "USD", 3, 1m, 1m, 0m, 0m, 0m, 0m, 1), PayrollCostRow.Create("HQ", 2027, 4, "", null, "EGP", 0, 0m, 0m, 0m, 0m, 0m, 0m, 2)
        ]), "payroll");

        tile.HasData.ShouldBeFalse();
    }

    [Fact]
    public void ThePipelineIsTheOpenOpportunitiesAmountAndWeightedAmountInTheCompanysCurrency()
    {
        OpportunityCopy Opp(string stage, decimal amount, decimal weighted, string currency = "EGP") => OpportunityCopy.Create("HQ", Guid.NewGuid(), stage, amount, weighted, currency, 1);

        var tile = Tile(Inputs(opportunities: [Opp("open", 10000m, 2500m), Opp("open", 5000m, 4000m), Opp("won", 7000m, 7000m), Opp("lost", 3000m, 0m), Opp("open", 800m, 100m, "USD")]), "pipeline");

        (tile.HasData, tile.Value, tile.DetailEn).ShouldBe((true, "15,000.00 EGP", "Weighted 6,500.00 EGP, 2 open deal(s); 1 in other currencies left out"));
    }

    [Fact]
    public void ThePipelineIsZeroNotNoDataWhenOpportunitiesExistButNoneIsOpen()
    {
        var tile = Tile(Inputs(opportunities: [OpportunityCopy.Create("HQ", Guid.NewGuid(), "won", 7000m, 7000m, "EGP", 1)]), "pipeline");

        (tile.HasData, tile.Value).ShouldBe((true, "0.00 EGP"));
    }

    [Fact]
    public void AnOpportunityTakesOnlyANewerVersionAndAnUnknownStageIsNeverOpen()
    {
        var key = Guid.NewGuid();
        var copy = OpportunityCopy.Create("hq", key, "open", 100m, 50m, "egp", 3);

        copy.Apply("won", 200m, 200m, "EGP", 2).ShouldBeFalse();
        copy.Apply("won", 200m, 200m, "EGP", 3).ShouldBeFalse();
        (copy.StageKind, copy.Amount, copy.IsOpen).ShouldBe(("open", 100m, true));
        copy.Apply("won", 200m, 200m, "EGP", 4).ShouldBeTrue();
        (copy.StageKind, copy.Amount, copy.IsOpen, copy.CompanyCode, copy.Currency).ShouldBe(("won", 200m, false, "HQ", "EGP"));
        copy.Apply("snoozed", 1m, 1m, "EGP", 5);
        copy.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void MoneyIsShownToTwoDecimalsWithTheCurrencyAndNeverANegativeZero()
    {
        DashboardTiles.Money(1234.565m, "EGP").ShouldBe("1,234.57 EGP");
        DashboardTiles.Money(-0.001m, "EGP").ShouldBe("0.00 EGP");
        DashboardTiles.Money(-5m, "USD").ShouldBe("-5.00 USD");
    }

    private static Core.BudgetAggregate.BudgetPlanRow Plan(int budget, int month, decimal expense, string status = "approved", int year = 2027, string currency = "EGP", int version = 1) =>
        Core.BudgetAggregate.BudgetPlanRow.Create("HQ", budget, year, month, "Original", status, currency, 1000m, expense, version);

    private static Core.BudgetAggregate.ActualMonth Spent(string account, int month, decimal debit, decimal credit = 0m, int year = 2027) =>
        Core.BudgetAggregate.ActualMonth.Create("HQ", account, year, month, debit, credit);

    private static Core.BudgetAggregate.AccountTypeCopy Kind(string code, string type) => Core.BudgetAggregate.AccountTypeCopy.Create("HQ", code, type, false, 1);

    private static IEnumerable<Core.BudgetAggregate.BudgetPlanRow> Year(int budget, decimal perMonth, string status = "approved") => Enumerable.Range(1, 12).Select(m => Plan(budget, m, perMonth, status));

    [Fact]
    public void TheBudgetTileIsExpenseSpentOverTheExpensePlanThroughThisMonthRevenueLeftOut()
    {
        var tile = Tile(Inputs(plans: Year(1, 100m), actuals: [Spent("5101", 1, 300m), Spent("5101", 6, 200m, 50m), Spent("4101", 3, 0m, 5000m), Spent("5101", 7, 9000m), Spent("5101", 2, 1m, 0m, 2026)],
            types: [Kind("5101", "Expense"), Kind("4101", "Revenue")]), "budget");

        (tile.HasData, tile.Value, tile.DetailEn).ShouldBe((true, "75.0%", "Original: 450.00 EGP of 600.00 EGP through month 6"));
        tile.DetailAr.ShouldBe("Original: 450.00 EGP من 600.00 EGP حتى الشهر 6");
    }

    [Fact]
    public void TheBudgetTileUsesTheNewestApprovedBudgetOfTheYearAndNothingElse()
    {
        var plans = Year(1, 100m).Concat(Year(2, 50m)).Concat(Year(3, 1m, "draft")).Concat(Enumerable.Range(1, 12).Select(m => Plan(4, m, 7m, year: 2026)));
        var tile = Tile(Inputs(plans: plans, actuals: [Spent("5101", 1, 150m)], types: [Kind("5101", "Expense")]), "budget");

        tile.Value.ShouldBe("50.0%"); // budget 2: 300 planned through June
    }

    [Fact]
    public void TheBudgetTileWithNoApprovedBudgetOfThisYearSaysNoDataAndWithNothingPlannedYetShowsTheSpending()
    {
        Tile(Inputs(plans: Year(1, 100m, "submitted")), "budget").HasData.ShouldBeFalse();
        Tile(Inputs(plans: Year(1, 100m).Select(r => Plan(r.BudgetId, r.Month, 100m, year: 2026))), "budget").DetailEn!.ShouldContain("2027");

        var none = Tile(Inputs(plans: Enumerable.Range(1, 12).Select(m => Plan(1, m, 0m)), actuals: [Spent("5101", 2, 80m)], types: [Kind("5101", "Expense")]), "budget");
        (none.HasData, none.Value).ShouldBe((true, "80.00 EGP"));
    }

    private static Core.ExpenseAggregate.ExpenseRow Exp(int claim, string category, DateOnly date, decimal amount, string currency = "EGP") =>
        Core.ExpenseAggregate.ExpenseRow.Create("HQ", claim, category, date, currency, amount, "JV-1", 1);

    [Fact]
    public void ExpensesAreTheLatestMonthOfBookedClaimsWithTheYearToDate()
    {
        var tile = Tile(Inputs(expenses:
        [
            Exp(1, "TRAVEL", new(2027, 1, 10), 100m), Exp(1, "MEALS", new(2027, 1, 10), 40m), Exp(2, "TRAVEL", new(2027, 5, 3), 60m), Exp(3, "MEALS", new(2027, 5, 20), 25m),
            Exp(3, "TRAVEL", new(2027, 5, 20), 15m), Exp(4, "TRAVEL", new(2026, 12, 1), 700m)
        ]), "expenses");

        (tile.HasData, tile.Value).ShouldBe((true, "100.00 EGP"));
        tile.DetailEn.ShouldBe("2027-05, 2 claim(s); 2027 to date 240.00 EGP");
        tile.DetailAr.ShouldContain("2027-05");
    }

    [Fact]
    public void ExpensesLeaveOutAnotherCurrencyAndAClaimSetToZero()
    {
        var tile = Tile(Inputs(expenses: [Exp(1, "TRAVEL", new(2027, 4, 1), 50m), Exp(2, "TRAVEL", new(2027, 5, 1), 0m), Exp(3, "TRAVEL", new(2027, 6, 1), 9000m, "USD")]), "expenses");

        (tile.HasData, tile.Value).ShouldBe((true, "50.00 EGP"));
    }

    private static Core.ProductionAggregate.ProductionOrderRow Order(string number, string status, decimal materials = 0m, decimal operations = 0m, DateOnly? completed = null, string currency = "EGP", int version = 1) =>
        Core.ProductionAggregate.ProductionOrderRow.Create("HQ", number, "BOOK", status, 100m, 0m, materials, operations, currency, completed, version);

    [Fact]
    public void TheProductionTileCountsOrdersInProgressAndShowsWhatWasCompletedThisMonthAtItsCost()
    {
        var tile = Tile(Inputs(production:
        [
            Order("WO-1", "in-progress"), Order("WO-2", "in-progress"), Order("WO-3", "released"), Order("WO-4", "cancelled"),
            Order("WO-5", "completed", 650m, 200m, new(2027, 6, 3)), Order("WO-6", "completed", 100m, 0m, new(2027, 5, 30)), Order("WO-7", "completed", 9000m, 0m, new(2027, 6, 4), "USD")
        ]), "production");

        (tile.HasData, tile.Value, tile.DrillTo).ShouldBe((true, "2", "erp-manufacturing/reports"));
        tile.DetailEn.ShouldBe("2 in progress, 1 released; 1 completed this month, cost 850.00 EGP");
        tile.DetailAr.ShouldContain("850.00");
    }

    [Fact]
    public void TheProductionTileWithNoOrderSaysNoDataAndNeedsTheManufacturingReadPermission()
    {
        Tile(Inputs(), "production").HasData.ShouldBeFalse();
        DashboardTiles.SourcePermissions[DashboardTiles.Production].ShouldBe("erp-manufacturing.orders.read");
    }

    private static Core.ProjectAggregate.ProjectRow Project(string code, string status, long version = 1, string currency = "EGP", params (int Year, int Month, decimal Cost, decimal Billed)[] months) =>
        Core.ProjectAggregate.ProjectRow.Create("HQ", code, status, "time-and-materials", currency, months.Select(m => new Core.ProjectAggregate.ProjectMonthFigure(m.Year, m.Month, m.Cost, m.Billed)), version);

    [Fact]
    public void TheProjectsTileCountsActiveProjectsAndShowsThisMonthsBilledCostAndMargin()
    {
        var tile = Tile(Inputs(projects:
        [
            Project("WEB", "active", 1, "EGP", (2027, 5, 1000m, 5000m), (2027, 6, 1300m, 1200m)),
            Project("APP", "completed", 1, "EGP", (2027, 6, 200m, 900m)),
            Project("NEW", "active"),
            Project("USD1", "active", 1, "USD", (2027, 6, 9000m, 0m))
        ]), "projects");

        (tile.HasData, tile.Value, tile.DrillTo).ShouldBe((true, "2", "erp-projects/reports"));
        tile.DetailEn.ShouldBe("2 active; this month billed 2,100.00 EGP, cost 1,500.00 EGP, margin 600.00 EGP");
        tile.DetailAr.ShouldContain("600.00");
    }

    [Fact]
    public void TheProjectsTileWithNoProjectSaysNoDataAndNeedsTheProjectsReportPermission()
    {
        Tile(Inputs(), "projects").HasData.ShouldBeFalse();
        DashboardTiles.SourcePermissions[DashboardTiles.Projects].ShouldBe("erp-projects.reports.read");
        DashboardTiles.Codes[^4].ShouldBe("projects");
    }

    [Fact]
    public void AProjectRowTakesANewerSendAndIgnoresAnOlderOne()
    {
        var row = Project("WEB", "draft", 10);

        row.Apply("active", "time-and-materials", "EGP", [new(2027, 6, 5m, 6m)], 11).ShouldBeTrue();
        row.Apply("draft", "time-and-materials", "EGP", [], 11).ShouldBeFalse();
        row.Apply("draft", "time-and-materials", "EGP", [], 5).ShouldBeFalse();
        (row.Status, row.SourceVersion, row.Months.Single().Billed).ShouldBe(("active", 11L, 6m));
    }

    [Fact]
    public void AnOrderRowTakesANewerVersionAndIgnoresAnOlderOne()
    {
        var row = Order("WO-1", "released");

        row.Apply("BOOK", "in-progress", 100m, 0m, 50m, 0m, "EGP", null, 2).ShouldBeTrue();
        row.Apply("BOOK", "released", 100m, 0m, 0m, 0m, "EGP", null, 2).ShouldBeFalse();
        (row.Status, row.IssuedMaterials, row.SourceVersion).ShouldBe(("in-progress", 50m, 2));
    }

    private static Core.GroupRunAggregate.GroupRunRow Run(string group, int year, int month, string status, decimal profit, long version = 1, string currency = "USD") =>
        Core.GroupRunAggregate.GroupRunRow.Create("HQ", group, year, month, status, currency, profit + 100m, 100m, profit, version);

    [Fact]
    public void TheGroupTileShowsTheLatestFinalRunsProfitInTheGroupsOwnCurrency()
    {
        var tile = Tile(Inputs(groupRuns: [Run("NILE", 2027, 4, "final", 500m), Run("NILE", 2027, 5, "final", 800m), Run("NILE", 2027, 6, "reopened", 0m)]), "group");

        (tile.HasData, tile.Value, tile.DrillTo).ShouldBe((true, "800.00 USD", "erp-consolidation/runs"));
        tile.DetailEn.ShouldBe("Group NILE, profit this year to 2027-05: revenue 900.00 USD, expenses 100.00 USD");
        tile.DetailAr.ShouldContain("900.00");
    }

    [Fact]
    public void TheGroupTileWithSeveralGroupsCountsThemAndListsTheLatestOfEach()
    {
        var tile = Tile(Inputs(groupRuns: [Run("NILE", 2027, 5, "final", 800m), Run("ATLAS", 2027, 3, "final", -50m, currency: "EUR"), Run("DRAFT", 2027, 5, "reopened", 0m)]), "group");

        (tile.Value, tile.DetailEn).ShouldBe(("2", "2 groups with a final run: ATLAS 2027-03: -50.00 EUR; NILE 2027-05: 800.00 USD"));
    }

    [Fact]
    public void TheGroupTileWithNoFinalRunSaysNoDataAndNeedsTheRunsReadPermission()
    {
        Tile(Inputs(groupRuns: [Run("NILE", 2027, 5, "reopened", 0m)]), "group").HasData.ShouldBeFalse();
        DashboardTiles.SourcePermissions[DashboardTiles.Group].ShouldBe("erp-consolidation.runs.read");
        DashboardTiles.Codes[^3].ShouldBe("group");
    }

    [Fact]
    public void AGroupRunRowTakesANewerSendAndIgnoresAnOlderOne()
    {
        var row = Run("nile", 2027, 5, "reopened", 0m, 10);

        row.Apply("final", "usd", 900m, 100m, 800m, 11).ShouldBeTrue();
        row.Apply("reopened", "usd", 0m, 0m, 0m, 11).ShouldBeFalse();
        row.Apply("reopened", "usd", 0m, 0m, 0m, 5).ShouldBeFalse();

        (row.GroupCode, row.Status, row.Currency, row.Profit, row.SourceVersion).ShouldBe(("NILE", "final", "USD", 800m, 11L));
    }

    private static Core.TaxReturnAggregate.TaxReturnRow Filed(int year, int period, int revision, decimal payable, long version = 1, decimal carried = 0m) =>
        Core.TaxReturnAggregate.TaxReturnRow.Create("HQ", year, period, "monthly", new DateOnly(year, period, 1), new DateOnly(year, period, 28), revision, revision == 1 ? "filed" : "amended", 126m, 70m, payable, carried, version);

    [Fact]
    public void TheTaxTileShowsTheLatestFiledPeriodsPayableAndSaysWhenItWasAmended()
    {
        var filed = Tile(Inputs(taxReturns: [Filed(2027, 2, 1, 10m), Filed(2027, 3, 1, 56m)]), "tax");
        var amended = Tile(Inputs(taxReturns: [Filed(2027, 3, 2, 70m, 2, 5m)]), "tax");

        (filed.HasData, filed.Value, filed.DrillTo).ShouldBe((true, "56.00 EGP", "erp-tax/returns"));
        filed.DetailEn.ShouldBe("VAT return 2027-03 (filed): output 126.00 EGP, input 70.00 EGP, carried forward 0.00 EGP");
        amended.DetailEn.ShouldContain("amended, revision 2");
        amended.DetailEn.ShouldContain("carried forward 5.00 EGP");
        amended.DetailAr.ShouldContain("معدل");
    }

    [Fact]
    public void TheTaxTileWithNoFiledReturnSaysNoDataAndNeedsTheReturnsReadPermission()
    {
        Tile(Inputs(), "tax").HasData.ShouldBeFalse();
        DashboardTiles.SourcePermissions[DashboardTiles.Tax].ShouldBe("erp-tax.returns.read");
        DashboardTiles.Codes[^2].ShouldBe("tax");
    }

    [Fact]
    public void ATaxReturnRowTakesANewerSendAndIgnoresAnOlderOne()
    {
        var row = Filed(2027, 3, 1, 56m, 10);

        row.Apply("monthly", new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 31), 2, "amended", 140m, 70m, 70m, 0m, 11).ShouldBeTrue();
        row.Apply("monthly", new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 31), 1, "filed", 126m, 70m, 56m, 0m, 11).ShouldBeFalse();

        (row.Revision, row.Status, row.Payable, row.SourceVersion).ShouldBe((2, "amended", 70m, 11L));
    }

    private static Core.BankReconciliationAggregate.BankReconciliationRow Recon(int id, string bank, int month, bool signed, decimal difference = 0m, int version = 1) =>
        Core.BankReconciliationAggregate.BankReconciliationRow.Create("HQ", id, bank, new DateOnly(2027, month, 1), new DateOnly(2027, month, 28), 100m, difference, signed, version);

    [Fact]
    public void TheBankTileShowsTheLatestSignedPeriodEndAndCountsDifferencesAndReopenings()
    {
        var tile = Tile(Inputs(bankReconciliations: [Recon(1, "CIB", 2, true), Recon(2, "CIB", 3, true, -12.5m), Recon(3, "NBE", 3, true, 2.5m), Recon(4, "NBE", 4, false)]), "bank");

        (tile.HasData, tile.Value, tile.DrillTo).ShouldBe((true, "2027-03-28", "erp-finance/reconciliation"));
        tile.DetailEn.ShouldBe("3 statement(s) signed on 2 account(s); 2 with a difference (15.00 EGP); 1 reopened");
        tile.DetailAr.ShouldNotBeNull().ShouldContain("15.00");
    }

    [Fact]
    public void TheBankTileWithOnlyReopenedStatementsSaysNoneIsSignedAndWithNoRowsSaysNoData()
    {
        var reopened = Tile(Inputs(bankReconciliations: [Recon(1, "CIB", 3, false)]), "bank");

        (reopened.HasData, reopened.Value).ShouldBe((true, "Not signed"));
        Tile(Inputs(), "bank").HasData.ShouldBeFalse();
        DashboardTiles.SourcePermissions[DashboardTiles.Bank].ShouldBe("erp-finance.reconciliation.read");
        DashboardTiles.Codes[^1].ShouldBe("bank");
    }

    [Fact]
    public void ABankReconciliationRowTakesANewerVersionAndIgnoresAnOlderOne()
    {
        var row = Recon(1, "CIB", 3, true, 0m, 5);

        row.Apply("CIB", new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 31), 100m, 0m, false, 6).ShouldBeTrue();
        row.Apply("CIB", new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 31), 100m, 0m, true, 6).ShouldBeFalse();
        row.Apply("CIB", new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 31), 100m, 0m, true, 2).ShouldBeFalse();

        (row.Signed, row.SourceVersion).ShouldBe((false, 6));
    }
}
