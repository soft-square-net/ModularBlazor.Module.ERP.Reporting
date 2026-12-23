using ModularBlazor.Module.ERP.Reporting.Core.PayrollAggregate;
using ModularBlazor.Module.ERP.Reporting.UseCases;
using ModularBlazor.Module.ERP.Reporting.UseCases.Payroll;

namespace ModularBlazor.Module.ERP.Reporting.UnitTests;

/// <summary>The payroll cost report's figures from rows in memory, the copy's version rule, and the period and grouping checks.</summary>
public sealed class PayrollCostRules
{
    private static readonly Guid Press = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Sales = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateOnly From = new(2027, 1, 1), To = new(2027, 12, 31);
    private static readonly DateTimeOffset Now = new(2027, 7, 1, 0, 0, 0, TimeSpan.Zero);

    private static PayrollCostRow Row(int month, Guid? unit, string? path, int headcount, decimal gross, decimal employer, string currency = "EGP", int version = 1, decimal net = 0m, int year = 2027) =>
        PayrollCostRow.Create("HQ", year, month, PayrollCostRow.KeyOf(unit), path, currency, headcount, gross, employer, 0m, 0m, 0m, net, version);

    private static PayrollCostReportDto Build(string group, params PayrollCostRow[] rows) => PayrollCostReport.Build("HQ", "EGP", From, To, group, rows, Now);

    [Fact]
    public void TotalCostIsGrossPayPlusTheEmployersInsurance()
    {
        var report = Build("department", Row(5, Press, "/hq/press", 3, 10000m, 1875m));

        var row = report.Rows.ShouldHaveSingleItem();
        (row.Gross, row.EmployerInsurance, row.TotalCost).ShouldBe((10000m, 1875m, 11875m));
        report.Totals.TotalCost.ShouldBe(11875m);
    }

    [Fact]
    public void ByDepartmentTheBiggestCostComesFirstAndNoDepartmentIsLastWithItsOwnName()
    {
        var report = Build("department",
            Row(5, null, null, 1, 90000m, 0m), Row(5, Press, "/hq/press", 3, 10000m, 1000m), Row(5, Sales, "/hq/sales", 2, 20000m, 2000m));

        report.Rows.Select(r => r.NameEn).ShouldBe(["/hq/sales", "/hq/press", "No department"]);
        report.Rows[2].Key.ShouldBe(PayrollCostReport.NoDepartment);
        report.Rows[2].NameAr.ShouldBe("بلا قسم");
    }

    [Fact]
    public void ADepartmentShowsItsOwnNameWhenOrganizationGaveOneAndItsPathWhenNot()
    {
        var names = new Dictionary<string, UnitName> { [Press.ToString("D")] = new("Press desk", "مكتب الصحافة") };
        var report = PayrollCostReport.Build("HQ", "EGP", From, To, "department",
            [Row(5, Press, "/hq/press", 3, 10000m, 1000m), Row(5, Sales, "/hq/sales", 2, 20000m, 2000m), Row(5, null, null, 1, 5000m, 0m)], Now, names);

        report.Rows.Select(r => (r.NameEn, r.NameAr)).ShouldBe([("/hq/sales", "/hq/sales"), ("Press desk", "مكتب الصحافة"), ("No department", "بلا قسم")]);
    }

    [Fact]
    public void ByDepartmentHeadcountIsTheLatestMonthsAndCostsAddUpOverTheMonths()
    {
        var report = Build("department", Row(4, Press, "/hq/press", 3, 1000m, 100m), Row(5, Press, "/hq/press", 5, 2000m, 200m), Row(5, Sales, "/hq/sales", 2, 500m, 50m));

        var press = report.Rows.Single(r => r.Key == Press.ToString("D"));
        (press.Headcount, press.Gross, press.TotalCost).ShouldBe((5, 3000m, 3300m));
        report.LatestMonth.ShouldBe("2027-05");
        report.Totals.Headcount.ShouldBe(7); // the latest month's, not 3 + 5 + 2
    }

    [Fact]
    public void ADepartmentWithNoOneInTheLatestMonthShowsHeadcountZero()
    {
        var report = Build("department", Row(4, Press, "/hq/press", 3, 1000m, 100m), Row(5, Sales, "/hq/sales", 2, 500m, 50m));

        report.Rows.Single(r => r.Key == Press.ToString("D")).Headcount.ShouldBe(0);
    }

    [Fact]
    public void ByMonthEachMonthSumsItsDepartmentsAndMonthsAreInDateOrder()
    {
        var report = Build("month", Row(6, Press, "/hq/press", 3, 1000m, 100m, net: 800m), Row(5, Press, "/hq/press", 3, 900m, 90m), Row(6, Sales, "/hq/sales", 2, 500m, 50m, net: 400m));

        report.Rows.Select(r => r.Key).ShouldBe(["2027-05", "2027-06"]);
        var june = report.Rows[1];
        (june.Headcount, june.Gross, june.EmployerInsurance, june.TotalCost, june.NetPay).ShouldBe((5, 1500m, 150m, 1650m, 1200m));
        report.Months.Select(m => m.Key).ShouldBe(["2027-05", "2027-06"]);
    }

    [Fact]
    public void TheDepartmentsNewestPathIsUsed()
    {
        var report = Build("department", Row(4, Press, "/hq/print", 3, 1000m, 100m), Row(5, Press, "/hq/press", 3, 1000m, 100m));

        report.Rows.ShouldHaveSingleItem().NameEn.ShouldBe("/hq/press");
    }

    [Fact]
    public void MonthsOutsideThePeriodAreLeftOutAndAMonthCountsWhenAnyDayOfItIsInThePeriod()
    {
        var rows = new[] { Row(12, Press, "/hq/press", 1, 100m, 0m, year: 2026), Row(1, Press, "/hq/press", 1, 200m, 0m), Row(3, Press, "/hq/press", 1, 400m, 0m), Row(1, Press, "/hq/press", 1, 800m, 0m, year: 2028) };

        var report = PayrollCostReport.Build("HQ", "EGP", new DateOnly(2027, 1, 31), new DateOnly(2027, 3, 1), "month", rows, Now);

        report.Rows.Select(r => r.Key).ShouldBe(["2027-01", "2027-03"]);
    }

    [Fact]
    public void OtherCurrencyMonthsAreCountedAndLeftOutOfEveryFigure()
    {
        var report = Build("department", Row(5, Press, "/hq/press", 3, 1000m, 100m), Row(5, Sales, "/hq/sales", 2, 999m, 0m, currency: "USD"), Row(6, Sales, "/hq/sales", 2, 999m, 0m, currency: "USD"));

        report.OtherCurrencyRuns.ShouldBe(2); // May and June
        report.Rows.ShouldHaveSingleItem();
        report.Totals.Gross.ShouldBe(1000m);
    }

    [Fact]
    public void NothingPostedGivesNoRowsAndZeroTotals()
    {
        var report = Build("department");

        report.Rows.ShouldBeEmpty();
        (report.Totals.TotalCost, report.Totals.Headcount, report.LatestMonth).ShouldBe((0m, 0, null));
    }

    [Fact]
    public void ANewerSendReplacesTheRowAndAnOlderOrRepeatedOneChangesNothing()
    {
        var row = Row(5, Press, "/hq/press", 3, 1000m, 100m, version: 2);

        row.Apply("/hq/press", "EGP", 9, 9m, 9m, 0m, 0m, 0m, 0m, 1).ShouldBeFalse(); // older
        row.Apply("/hq/press", "EGP", 9, 9m, 9m, 0m, 0m, 0m, 0m, 2).ShouldBeFalse(); // the same send again
        row.Gross.ShouldBe(1000m);
        row.Apply("/hq/press", "EGP", 4, 1500m, 150m, 0m, 0m, 0m, 0m, 3).ShouldBeTrue();
        (row.Headcount, row.Gross, row.SourceVersion).ShouldBe((4, 1500m, 3));
    }

    [Fact]
    public void NoUnitMeansTheEmptyDepartmentKey()
    {
        PayrollCostRow.KeyOf(null).ShouldBe("");
        PayrollCostRow.KeyOf(Guid.Empty).ShouldBe("");
        PayrollCostRow.KeyOf(Press).ShouldBe("11111111-1111-1111-1111-111111111111");
    }

    [Theory]
    [InlineData(null, "department")]
    [InlineData("", "department")]
    [InlineData(" Month ", "month")]
    [InlineData("item", null)]
    public void TheGroupingIsDepartmentOrMonth(string? text, string? expected) => PayrollCostGroups.Parse(text).ShouldBe(expected);

    [Fact]
    public void ThePeriodMustBeInOrderAndNoLongerThanFiveYears()
    {
        PayrollCostReport.CheckPeriod(new DateOnly(2027, 2, 1), new DateOnly(2027, 1, 1)).ShouldNotBeNull();
        PayrollCostReport.CheckPeriod(new DateOnly(2020, 1, 1), new DateOnly(2027, 1, 1)).ShouldNotBeNull();
        PayrollCostReport.CheckPeriod(new DateOnly(2027, 1, 1), new DateOnly(2027, 12, 31)).ShouldBeNull();
        PayrollCostReport.DefaultPeriod(new DateOnly(2027, 6, 15)).ShouldBe((new DateOnly(2027, 1, 1), new DateOnly(2027, 6, 15)));
    }

    [Fact]
    public void TheExportIsAWorkbookInTheLanguageAsked()
    {
        var report = Build("department", Row(5, Press, "/hq/press", 3, 10000m, 1875m, net: 8000m));

        var english = PayrollCostExport.Build(report, arabic: false);
        var arabic = PayrollCostExport.Build(report, arabic: true);

        english.FileName.ShouldBe("payroll-cost-HQ-department.xlsx");
        english.Content.Length.ShouldBeGreaterThan(100);
        arabic.Content.ShouldNotBe(english.Content);
    }
}
