using ModularBlazor.Module.ERP.Reporting.Admin.Pages;
using soft.square.net.ModularBlazor.Abstractions.MudTail;
using ModularBlazor.Module.ERP.Reporting.Client;

namespace ModularBlazor.Module.ERP.Reporting.Admin.Tests;

public sealed class CashFlowPageTests : ReportingTestContext
{
    private IRenderedComponent<CashFlow> Render()
    {
        var page = Render<CashFlow>();
        page.WaitForAssertion(() => Api.Calls.ShouldContain(("GET", "/api/erp-reporting/cash-flow/HQ")));
        page.WaitForAssertion(() => page.Find("#rp-cash-card"));
        return page;
    }

    [Fact]
    public void InEnglishItShowsTheSummaryTheTotalsAndTheNotes() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-cash-card h2").TextContent.ShouldBe("Cash flow forecast (EGP)");
        page.Find("#rp-period").TextContent.ShouldBe("2027-06-15 .. 2027-09-13");
        page.Find("#rp-opening").TextContent.ShouldBe("10,000.00");
        page.Find("#rp-lowest").TextContent.ShouldBe("-250.75");
        page.Find("#rp-lowest-week").TextContent.ShouldBe("2");
        page.Find("#rp-t-receipts").TextContent.ShouldBe("1,200.50");
        page.Find("#rp-t-payroll").TextContent.ShouldBe("900.00");
        page.Find("#rp-t-closing").TextContent.ShouldBe("1,000.00");
        page.Find("#rp-n-overdue").TextContent.ShouldBe("3 overdue documents are counted in week 1.");
        page.Find("#rp-n-projected").TextContent.ShouldBe("Payroll for 2 month ends is projected from the latest known run (HQ-2027-06); it is an assumption.");
        page.Find("#rp-n-later").TextContent.ShouldBe("5 documents are due after the 13 weeks and are not in the table.");
        page.Find("#rp-n-other").TextContent.ShouldBe("4 documents in other currencies are left out.");
        page.Find("#rp-n-other-payroll").TextContent.ShouldBe("1 payroll runs in other currencies are left out.");
        page.FindAll("#rp-n-banks").Count.ShouldBe(0);
    });

    [Fact]
    public void InArabicTheTextsAreArabic() => InCulture("ar", () =>
    {
        var page = Render();

        page.Find("#rp-cash-card h2").TextContent.ShouldBe("توقع التدفق النقدي (EGP)");
        page.Find("#rp-n-overdue").TextContent.ShouldBe("3 مستندات متأخرة تحتسب في الأسبوع 1.");
        page.Find("#rp-n-other").TextContent.ShouldBe("4 مستندات بعملات أخرى مستبعدة.");
        page.Find("#rp-negative").TextContent.ShouldBe("الرصيد ينخفض إلى ما دون الصفر في الأسبوع 2.");
        page.Markup.ShouldNotContain("left out");
        page.Markup.ShouldNotContain("overdue documents");
    });

    [Fact]
    public void ALowestBalanceBelowZeroIsInTheWarningStyleAndAPositiveOneIsNot()
    {
        var page = Render();

        page.Find("#rp-lowest-box").ClassList.ShouldContain("rp-warn");
        page.Find("#rp-negative").ClassList.ShouldContain("rp-warn");

        Api.Answers["/api/erp-reporting/cash-flow/HQ"] = Api.Answers["/api/erp-reporting/cash-flow/HQ"].Replace("\"lowestIsNegative\": true", "\"lowestIsNegative\": false");
        page.Find("#rp-filter").Submit();

        page.WaitForAssertion(() =>
        {
            page.FindAll("#rp-negative").Count.ShouldBe(0);
            page.Find("#rp-lowest-box").ClassList.ShouldNotContain("rp-warn");
        });
    }

    [Fact]
    public void TheWeeksAreOneMudTailTableAndTheOverdueRowIsFirst()
    {
        var page = Render();

        page.WaitForAssertion(() => page.FindComponents<MudTailDataTable>().Count.ShouldBe(1));
        var overdue = CashRowView.OfOverdue(new CashOverdueDto { Receipts = 300m, Payments = 80m }, "Overdue (counted in week 1)");
        overdue.ShouldBe(new CashTableRow("overdue", "Overdue (counted in week 1)", "-", "300.00", "80.00", "-", "-", "-"));
    }

    [Fact]
    public void TheWeekRowsAreFormattedAndAProjectedWeekIsMarked()
    {
        var week = new CashWeekDto { Number = 3, From = new DateOnly(2027, 6, 29), To = new DateOnly(2027, 7, 5), Receipts = 1200.5m, Payments = 0m, Payroll = 900m, Net = 300.5m, ClosingBalance = -5m, PayrollProjected = true };

        CashRowView.Of(week, "3 (payroll projected)").ShouldBe(new CashTableRow("w3", "3 (payroll projected)", "2027-06-29 .. 2027-07-05", "1,200.50", "0.00", "900.00", "300.50", "-5.00"));
        CashRowView.Of(new CashWeekDto { Number = 4, From = new DateOnly(2027, 7, 6), To = new DateOnly(2027, 7, 12) }, "x").Week.ShouldBe("4");
    }

    [Fact]
    public void TheAsOfDateGoesToTheServer()
    {
        var page = Render();
        Api.Queries.Clear();

        page.Find("#rp-c-asof").Change("2027-06-20");
        page.Find("#rp-filter").Submit();

        page.WaitForAssertion(() => Api.Queries.ShouldContain(q => q.Contains("asOf=2027-06-20")));
    }

    [Fact]
    public void ExportAsksForTheWorkbookAndOffersItForDownload()
    {
        var page = Render();

        page.Find("#rp-export").Click();

        page.WaitForAssertion(() => Api.Calls.ShouldContain(("GET", "/api/erp-reporting/cash-flow/HQ/export")));
        page.WaitForAssertion(() => page.Find("#rp-download").GetAttribute("download").ShouldBe("cash-flow-HQ.xlsx"));
    }

    [Fact]
    public void ThePageHasNoChart() => Render().Markup.ShouldNotContain("chart", Case.Insensitive);
}
