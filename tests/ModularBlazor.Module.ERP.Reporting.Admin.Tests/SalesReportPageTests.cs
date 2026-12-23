using ModularBlazor.Module.ERP.Reporting.Admin.Pages;
using soft.square.net.ModularBlazor.Abstractions.MudTail;
using ModularBlazor.Module.ERP.Reporting.Client;

namespace ModularBlazor.Module.ERP.Reporting.Admin.Tests;

public sealed class SalesReportPageTests : ReportingTestContext
{
    private IRenderedComponent<SalesReport> Render()
    {
        var page = Render<SalesReport>();
        page.WaitForAssertion(() => Api.Calls.ShouldContain(("GET", "/api/erp-reporting/sales/HQ")));
        page.WaitForAssertion(() => page.Find("#rp-sales-card"));
        return page;
    }

    [Fact]
    public void InEnglishItShowsTheTotalsRowAndTheNotes() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-t-revenue").TextContent.ShouldBe("1,200.50");
        page.Find("#rp-t-quantity").TextContent.ShouldBe("12");
        page.Find("#rp-t-cost").TextContent.ShouldBe("750.00");
        page.Find("#rp-t-margin").TextContent.ShouldBe("450.50");
        page.Find("#rp-t-percent").TextContent.ShouldBe("37.5 %");
        page.Find("#rp-period").TextContent.ShouldBe("2027-01-01 .. 2027-03-15");
        page.Find("#rp-other").TextContent.ShouldBe("2 documents in other currencies are left out.");
        page.Find("#rp-unassigned").TextContent.ShouldBe("3 cost lines have no known customer or date (shown as unassigned).");
        page.Find("#rp-sales-card h2").TextContent.ShouldBe("Sales by customer (EGP)");
    });

    [Fact]
    public void InArabicTheTextsAndTheCustomerNamesAreArabic() => InCulture("ar", () =>
    {
        var page = Render();

        page.Find("#rp-sales-card h2").TextContent.ShouldBe("المبيعات حسب العميل (EGP)");
        page.Find("#rp-other").TextContent.ShouldBe("2 مستندات بعملات أخرى مستبعدة.");
        page.Find("#rp-unassigned").TextContent.ShouldContain("بنود تكلفة بلا عميل أو تاريخ معروف");
        page.Markup.ShouldNotContain("left out");
    });

    [Fact]
    public void TheRowsAreFormattedInTheLanguageOfTheUser()
    {
        var delta = new SalesRowDto { Key = "C1", NameEn = "Delta Books", NameAr = "دلتا للكتب", Revenue = 1200.5m, Quantity = 12m, Cost = 700m, Margin = 500.5m, MarginPercent = 41.7m };
        var unassigned = new SalesRowDto { Key = "~unassigned", NameEn = "Unassigned", NameAr = "غير محدد", Cost = 50m, Margin = -50m };

        SalesRowView.Of(delta, arabic: false).ShouldBe(new SalesTableRow("C1", "Delta Books", "C1", "1,200.50", "12", "700.00", "500.50", "41.7 %"));
        SalesRowView.Of(delta, arabic: true).Name.ShouldBe("دلتا للكتب");
        SalesRowView.Of(unassigned, arabic: true).ShouldBe(new SalesTableRow("~unassigned", "غير محدد", "", "0.00", "0", "50.00", "-50.00", "-"));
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
        page.Find("#rp-f-group").Change("item");
        page.Find("#rp-filter").Submit();

        page.WaitForAssertion(() => Api.Queries.ShouldContain(q => q.Contains("from=2027-01-01") && q.Contains("to=2027-02-28") && q.Contains("group=item")));
    }

    [Fact]
    public void ExportAsksForTheWorkbookAndOffersItForDownload()
    {
        var page = Render();
        page.FindAll("#rp-download").Count.ShouldBe(0);

        page.Find("#rp-export").Click();

        page.WaitForAssertion(() => Api.Calls.ShouldContain(("GET", "/api/erp-reporting/sales/HQ/export")));
        page.WaitForAssertion(() =>
        {
            page.Find("#rp-download").GetAttribute("download").ShouldBe("sales-HQ-customer.xlsx");
            page.Find("#rp-download").GetAttribute("href").ShouldBe("data:application/vnd.openxmlformats-officedocument.spreadsheetml.sheet;base64,UEs=");
        });
    }

    [Fact]
    public void ThePageHasNoChart() => Render().Markup.ShouldNotContain("chart", Case.Insensitive);
}
