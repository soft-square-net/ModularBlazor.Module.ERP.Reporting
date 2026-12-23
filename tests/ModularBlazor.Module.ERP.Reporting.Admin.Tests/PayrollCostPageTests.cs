using ModularBlazor.Module.ERP.Reporting.Admin.Pages;
using soft.square.net.ModularBlazor.Abstractions.MudTail;
using ModularBlazor.Module.ERP.Reporting.Client;

namespace ModularBlazor.Module.ERP.Reporting.Admin.Tests;

public sealed class PayrollCostPageTests : ReportingTestContext
{
    private IRenderedComponent<PayrollCost> Render()
    {
        var page = Render<PayrollCost>();
        page.WaitForAssertion(() => Api.Calls.ShouldContain(("GET", "/api/erp-reporting/payroll-cost/HQ")));
        page.WaitForAssertion(() => page.Find("#rp-payroll-card"));
        return page;
    }

    [Fact]
    public void InEnglishItShowsTheTotalsRowAndTheNotes() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-t-headcount").TextContent.ShouldBe("4");
        page.Find("#rp-t-gross").TextContent.ShouldBe("40,000.00");
        page.Find("#rp-t-employer").TextContent.ShouldBe("7,500.00");
        page.Find("#rp-t-cost").TextContent.ShouldBe("47,500.00");
        page.Find("#rp-t-net").TextContent.ShouldBe("32,000.00");
        page.Find("#rp-period").TextContent.ShouldBe("2027-01-01 .. 2027-06-15");
        page.Find("#rp-latest").TextContent.ShouldBe("Headcount is that of 2027-06, the latest month in the period.");
        page.Find("#rp-other").TextContent.ShouldBe("1 months of runs in other currencies are left out.");
        page.Find("#rp-privacy").TextContent.ShouldContain("A department of one person shows that person's pay.");
        page.Find("#rp-payroll-card h2").TextContent.ShouldBe("Payroll cost by department (EGP)");
    });

    [Fact]
    public void InArabicTheTextsAreArabic() => InCulture("ar", () =>
    {
        var page = Render();

        page.Find("#rp-payroll-card h2").TextContent.ShouldBe("تكلفة الرواتب حسب القسم (EGP)");
        page.Find("#rp-other").TextContent.ShouldBe("1 أشهر من مسيرات بعملات أخرى مستبعدة.");
        page.Find("#rp-privacy").TextContent.ShouldContain("هذه إجماليات لكل قسم");
        page.Markup.ShouldNotContain("left out");
    });

    [Fact]
    public void TheRowsAreFormattedInTheLanguageOfTheUser()
    {
        var press = new PayrollCostRowDto { Key = "u1", NameEn = "/hq/press", NameAr = "/hq/press", Headcount = 4, Gross = 40000m, EmployerInsurance = 7500m, TotalCost = 47500m, EmployeeInsurance = 4400m, IncomeTax = 3000.5m, Deductions = 300m, NetPay = 32299.5m };
        var none = new PayrollCostRowDto { Key = "~none", NameEn = "No department", NameAr = "بلا قسم" };

        PayrollCostRowView.Of(press, arabic: false).ShouldBe(new PayrollCostTableRow("u1", "/hq/press", "4", "40,000.00", "7,500.00", "47,500.00", "4,400.00", "3,000.50", "300.00", "32,299.50"));
        PayrollCostRowView.Of(none, arabic: true).Name.ShouldBe("بلا قسم");
        PayrollCostRowView.Of(none, arabic: false).Gross.ShouldBe("0.00");
    }

    [Fact]
    public void HasATableForTheRowsAndOneForTheMonthlyTotals()
    {
        var page = Render();

        page.WaitForAssertion(() => page.FindComponents<MudTailDataTable>().Count.ShouldBe(2));
        page.Find("#rp-months-card h2").TextContent.ShouldBe("Monthly totals");
    }

    [Fact]
    public void TheFiltersGoToTheServer()
    {
        var page = Render();
        Api.Queries.Clear();

        page.Find("#rp-f-from").Change("2027-01-01");
        page.Find("#rp-f-to").Change("2027-02-28");
        page.Find("#rp-f-group").Change("month");
        page.Find("#rp-filter").Submit();

        page.WaitForAssertion(() => Api.Queries.ShouldContain(q => q.Contains("from=2027-01-01") && q.Contains("to=2027-02-28") && q.Contains("group=month")));
    }

    [Fact]
    public void ExportAsksForTheWorkbookAndOffersItForDownload()
    {
        var page = Render();
        page.FindAll("#rp-download").Count.ShouldBe(0);

        page.Find("#rp-export").Click();

        page.WaitForAssertion(() => Api.Calls.ShouldContain(("GET", "/api/erp-reporting/payroll-cost/HQ/export")));
        page.WaitForAssertion(() => page.Find("#rp-download").GetAttribute("download").ShouldBe("payroll-cost-HQ-department.xlsx"));
    }

    [Fact]
    public void ThePageHasNoChart() => Render().Markup.ShouldNotContain("chart", Case.Insensitive);
}
