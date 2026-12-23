using ModularBlazor.Module.ERP.Reporting.Core.SalesAggregate;
using ModularBlazor.Module.ERP.Reporting.UseCases.Sales;

namespace ModularBlazor.Module.ERP.Reporting.UnitTests;

/// <summary>The sales report's figures from rows in memory: margin, grouping, the joins of cost to customer and date, and what is left out.</summary>
public sealed class SalesReportRules
{
    private static readonly DateOnly From = new(2027, 1, 1), To = new(2027, 12, 31);
    private static readonly DateTimeOffset Now = new(2027, 6, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly IReadOnlyDictionary<string, DateOnly> NoDates = new Dictionary<string, DateOnly>();
    private static readonly IReadOnlyDictionary<string, string> NoOrders = new Dictionary<string, string>();
    private static readonly IReadOnlyDictionary<string, (string En, string Ar)> NoItems = new Dictionary<string, (string, string)>();

    private static SaleRow Sale(string number, string date, string party, string? item, decimal quantity, decimal net, string kind = "invoice", string currency = "EGP", int line = 1) =>
        SaleRow.Create("HQ", kind, number, line, DateOnly.Parse(date), party, party + " Co", "شركة " + party, currency, item, quantity, net);

    private static DeliveryCostRow Cost(string document, string order, string item, decimal quantity, decimal unitCost, int line = 1) =>
        DeliveryCostRow.Create("HQ", document, line, order, item, quantity, unitCost, null);

    private static SalesReportDto Build(string group, IEnumerable<SaleRow> sales, IEnumerable<DeliveryCostRow>? costs = null, IReadOnlyDictionary<string, DateOnly>? dates = null,
        IReadOnlyDictionary<string, string>? orders = null, IReadOnlyDictionary<string, (string En, string Ar)>? items = null) =>
        SalesReport.Build("HQ", "EGP", From, To, group, sales, costs ?? [], dates ?? NoDates, orders ?? NoOrders, items ?? NoItems, Now);

    [Theory]
    [InlineData(1000, 600, 400, 40.0)]
    [InlineData(300, 200, 100, 33.3)]
    [InlineData(200, 250, -50, -25.0)]
    public void MarginIsRevenueLessCostAndThePercentIsOfRevenue(double revenue, double cost, double margin, double percent)
    {
        var row = SalesReport.Row("K", "K", "K", (decimal)revenue, 1m, (decimal)cost);

        row.Margin.ShouldBe((decimal)margin);
        row.MarginPercent.ShouldBe((decimal)percent);
    }

    [Fact]
    public void NoRevenueMeansNoPercent()
    {
        var row = SalesReport.Row("K", "K", "K", 0m, 0m, 50m);

        row.Margin.ShouldBe(-50m);
        row.MarginPercent.ShouldBeNull();
    }

    [Fact]
    public void ACreditNoteIsStoredNegativeWhateverSignTheEventHad()
    {
        var a = Sale("CN-1", "2027-02-01", "C1", "A", 2m, 100m, "credit-note");
        var b = Sale("CN-2", "2027-02-01", "C1", "A", -2m, -100m, "credit-note");

        (a.Quantity, a.Net).ShouldBe((-2m, -100m));
        (b.Quantity, b.Net).ShouldBe((-2m, -100m));
    }

    [Fact]
    public void AnInvoiceAndACreditNoteNetOutByCustomer()
    {
        var report = Build("customer", [Sale("I-1", "2027-02-01", "C1", "A", 10m, 1000m), Sale("CN-1", "2027-02-10", "C1", "A", 2m, 300m, "credit-note")]);

        var row = report.Rows.ShouldHaveSingleItem();
        (row.Key, row.Revenue, row.Quantity).ShouldBe(("C1", 700m, 8m));
        report.Totals.Revenue.ShouldBe(700m);
    }

    [Fact]
    public void CustomersAreSortedByRevenueAndNamedInBothLanguages()
    {
        var report = Build("customer", [Sale("I-1", "2027-02-01", "C1", "A", 1m, 100m), Sale("I-2", "2027-02-02", "C2", "A", 1m, 900m)]);

        report.Rows.Select(r => r.Key).ShouldBe(["C2", "C1"]);
        (report.Rows[0].NameEn, report.Rows[0].NameAr).ShouldBe(("C2 Co", "شركة C2"));
    }

    [Fact]
    public void GroupingByItemPutsLinesWithNoItemUnderNoItemAndUsesItemNames()
    {
        var items = new Dictionary<string, (string En, string Ar)> { ["A"] = ("Paper", "ورق") };
        var report = Build("item", [Sale("I-1", "2027-02-01", "C1", "A", 1m, 100m), Sale("I-2", "2027-02-02", "C1", null, 0m, 50m), Sale("I-3", "2027-02-03", "C1", "B", 2m, 10m)], items: items);

        report.Rows.Select(r => r.Key).ShouldBe(["A", "B", SalesReport.NoItem]);
        (report.Rows[0].NameEn, report.Rows[0].NameAr).ShouldBe(("Paper", "ورق"));
        (report.Rows[1].NameEn, report.Rows[1].NameAr).ShouldBe(("B", "B"));
        (report.Rows[2].NameEn, report.Rows[2].NameAr).ShouldBe(("No item", "بلا صنف"));
    }

    [Fact]
    public void GroupingByMonthIsInDateOrderAndTheMonthSeriesIsAlwaysThere()
    {
        var sales = new[] { Sale("I-1", "2027-03-05", "C1", "A", 1m, 30m), Sale("I-2", "2027-01-05", "C1", "A", 1m, 10m), Sale("I-3", "2027-03-25", "C2", "A", 1m, 5m) };

        var byMonth = Build("month", sales);
        var byCustomer = Build("customer", sales);

        byMonth.Rows.Select(r => (r.Key, r.Revenue)).ShouldBe([("2027-01", 10m), ("2027-03", 35m)]);
        byCustomer.Months.Select(r => (r.Key, r.Revenue)).ShouldBe([("2027-01", 10m), ("2027-03", 35m)]);
    }

    [Fact]
    public void OnlyTheDaysOfThePeriodCount()
    {
        var report = Build("customer", [Sale("I-0", "2026-12-31", "C1", "A", 1m, 1m), Sale("I-1", "2027-01-01", "C1", "A", 1m, 10m), Sale("I-2", "2027-12-31", "C1", "A", 1m, 100m), Sale("I-3", "2028-01-01", "C1", "A", 1m, 1000m)]);

        report.Totals.Revenue.ShouldBe(110m);
    }

    [Fact]
    public void ADocumentInAnotherCurrencyIsCountedOnceAndNotSummed()
    {
        var report = Build("customer", [Sale("I-1", "2027-02-01", "C1", "A", 1m, 100m), Sale("I-2", "2027-02-01", "C1", "A", 1m, 5m, currency: "USD"), Sale("I-2", "2027-02-01", "C1", "B", 1m, 5m, currency: "USD", line: 2)]);

        report.Totals.Revenue.ShouldBe(100m);
        report.OtherCurrencyDocuments.ShouldBe(1);
    }

    [Fact]
    public void CostGoesToTheCustomerOfTheOrderAndTheMonthOfTheStockDocument()
    {
        var dates = new Dictionary<string, DateOnly> { ["ST-1"] = new(2027, 2, 10) };
        var orders = new Dictionary<string, string> { ["SO-1"] = "C1" };
        var sales = new[] { Sale("I-1", "2027-02-01", "C1", "A", 10m, 1000m) };
        var costs = new[] { Cost("ST-1", "SO-1", "A", 10m, 60.5m) };

        var report = Build("customer", sales, costs, dates, orders);

        var row = report.Rows.ShouldHaveSingleItem();
        (row.Cost, row.Margin, row.MarginPercent).ShouldBe((605m, 395m, 39.5m));
        report.UnassignedCostLines.ShouldBe(0);
        Build("item", sales, costs, dates, orders).Rows.ShouldHaveSingleItem().Cost.ShouldBe(605m);
        Build("month", sales, costs, dates, orders).Rows.ShouldHaveSingleItem().Cost.ShouldBe(605m);
    }

    [Fact]
    public void CostWithNoKnownCustomerIsUnassignedByCustomerButStillInItsItemAndMonth()
    {
        var dates = new Dictionary<string, DateOnly> { ["ST-1"] = new(2027, 2, 10) };
        var costs = new[] { Cost("ST-1", "SO-9", "A", 1m, 40m) };

        var byCustomer = Build("customer", [], costs, dates);
        var byItem = Build("item", [], costs, dates);

        byCustomer.Rows.ShouldHaveSingleItem().Key.ShouldBe(SalesReport.Unassigned);
        byCustomer.UnassignedCostLines.ShouldBe(1);
        byItem.Rows.ShouldHaveSingleItem().Key.ShouldBe("A");
        byItem.Months.ShouldHaveSingleItem().Cost.ShouldBe(40m);
    }

    [Fact]
    public void CostWithNoKnownDateIsUnassignedInEveryGroupingAndInTheTotal()
    {
        var orders = new Dictionary<string, string> { ["SO-1"] = "C1" };
        var costs = new[] { Cost("ST-1", "SO-1", "A", 1m, 40m) };

        foreach (var group in new[] { "customer", "item", "month" })
        {
            var report = Build(group, [], costs, orders: orders);
            report.Rows.ShouldHaveSingleItem().Key.ShouldBe(SalesReport.Unassigned);
            report.Totals.Cost.ShouldBe(40m);
            report.UnassignedCostLines.ShouldBe(1);
            report.Months.ShouldBeEmpty();
        }
    }

    [Fact]
    public void ACostOutsideThePeriodIsNotCounted()
    {
        var dates = new Dictionary<string, DateOnly> { ["ST-1"] = new(2026, 12, 31) };

        var report = Build("item", [], [Cost("ST-1", "SO-1", "A", 1m, 40m)], dates);

        report.Rows.ShouldBeEmpty();
        report.Totals.Cost.ShouldBe(0m);
    }

    [Fact]
    public void AReversalWithNegativeQuantitiesTakesCostBack()
    {
        var dates = new Dictionary<string, DateOnly> { ["ST-1"] = new(2027, 2, 10), ["ST-2"] = new(2027, 2, 12) };
        var orders = new Dictionary<string, string> { ["SO-1"] = "C1" };

        var report = Build("customer", [], [Cost("ST-1", "SO-1", "A", 10m, 5m), Cost("ST-2", "SO-1", "A", -4m, 5m)], dates, orders);

        report.Rows.ShouldHaveSingleItem().Cost.ShouldBe(30m);
    }

    [Fact]
    public void TheTotalsRowEqualsTheSumOfTheRowsInEveryGrouping()
    {
        var dates = new Dictionary<string, DateOnly> { ["ST-1"] = new(2027, 2, 10) };
        var orders = new Dictionary<string, string> { ["SO-1"] = "C1" };
        var sales = new[] { Sale("I-1", "2027-02-01", "C1", "A", 10m, 1000m), Sale("I-2", "2027-03-01", "C2", null, 0m, 50m) };
        var costs = new[] { Cost("ST-1", "SO-1", "A", 10m, 33.333m), Cost("ST-X", "SO-7", "B", 2m, 1m) };

        foreach (var group in new[] { "customer", "item", "month" })
        {
            var report = Build(group, sales, costs, dates, orders);
            report.Rows.Sum(r => r.Revenue).ShouldBe(report.Totals.Revenue);
            report.Rows.Sum(r => r.Cost).ShouldBe(report.Totals.Cost);
            report.Totals.Revenue.ShouldBe(1050m);
            report.Totals.Cost.ShouldBe(335.33m);
        }
    }

    [Theory]
    [InlineData(null, "customer")]
    [InlineData("", "customer")]
    [InlineData("Item", "item")]
    [InlineData(" MONTH ", "month")]
    [InlineData("week", null)]
    public void TheGroupingIsOneOfThreeAndDefaultsToCustomer(string? given, string? expected) => SalesGroups.Parse(given).ShouldBe(expected);

    [Fact]
    public void ThePeriodDefaultsToTheYearSoFarAndIsRefusedWhenBackwardsOrOverFiveYears()
    {
        SalesReport.DefaultPeriod(new DateOnly(2027, 6, 15)).ShouldBe((new DateOnly(2027, 1, 1), new DateOnly(2027, 6, 15)));
        SalesReport.CheckPeriod(new DateOnly(2027, 2, 1), new DateOnly(2027, 1, 1)).ShouldNotBeNull();
        SalesReport.CheckPeriod(new DateOnly(2020, 1, 1), new DateOnly(2025, 1, 1)).ShouldBeNull();
        SalesReport.CheckPeriod(new DateOnly(2020, 1, 1), new DateOnly(2025, 1, 2)).ShouldNotBeNull();
    }
}
