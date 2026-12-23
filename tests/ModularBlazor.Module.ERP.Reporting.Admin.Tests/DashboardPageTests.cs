using ModularBlazor.Module.ERP.Reporting.Admin.Pages;

namespace ModularBlazor.Module.ERP.Reporting.Admin.Tests;

public sealed class DashboardPageTests : ReportingTestContext
{
    private IRenderedComponent<Dashboard> Render()
    {
        var page = Render<Dashboard>();
        page.WaitForAssertion(() => Api.Calls.ShouldContain(("GET", "/api/erp-reporting/dashboard/HQ")));
        page.WaitForAssertion(() => page.Find("#rp-company-card"));
        return page;
    }

    [Fact]
    public void InEnglishItShowsTheCompanyAndSevenFigureCardsThatLinkToTheirScreens() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-company-name").TextContent.ShouldBe("Nile Press");
        page.Find("#rp-company-code").TextContent.ShouldBe("HQ");
        page.Find("#rp-currency").TextContent.ShouldBe("EGP");
        page.Find("#rp-generated").TextContent.ShouldBe("2027-03-15 09:00 UTC");
        page.FindAll("#rp-empty").Count.ShouldBe(0);
        page.FindAll("#rp-tiles a.rp-tile").Select(a => a.Id).ShouldBe(
            ["rp-tile-cash", "rp-tile-receivables", "rp-tile-payables", "rp-tile-sales", "rp-tile-stock", "rp-tile-payroll", "rp-tile-pipeline"]);
        page.Find("#rp-tile-cash").GetAttribute("href").ShouldBe("erp-reporting/cash-flow");
        page.Find("#rp-tile-receivables").GetAttribute("href").ShouldBe("erp-finance/ageing");
        page.Find("#rp-tile-stock").GetAttribute("href").ShouldBe("erp-inventory/stock-value");
        page.Find("#rp-tile-pipeline").GetAttribute("href").ShouldBe("erp-crm/opportunities");
        page.Find("#rp-tile-cash h3").TextContent.ShouldBe("Cash");
        page.Find("#rp-tile-cash .rp-tile-value").TextContent.ShouldBe("10,400.00 EGP");
        page.Find("#rp-tile-receivables .rp-tile-detail").TextContent.ShouldBe("Overdue 740.00 EGP");
        page.Find("#rp-link-sales").GetAttribute("href").ShouldBe("erp-reporting/sales");
        page.Find("#rp-link-cash").GetAttribute("href").ShouldBe("erp-reporting/cash-flow");
    });

    [Fact]
    public void ACardWhoseSourceHasSentNothingSaysNoDataYetInsteadOfZero() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-tile-payables").ClassList.ShouldContain("rp-tile-empty");
        page.Find("#rp-tile-payables .rp-tile-value").TextContent.ShouldBe("-");
        page.Find("#rp-tile-payables .rp-tile-nodata").TextContent.ShouldBe("No data yet");
        page.FindAll("#rp-tile-cash .rp-tile-nodata").Count.ShouldBe(0);
        page.FindAll(".rp-tile-nodata").Count.ShouldBe(1);
    });

    [Fact]
    public void InArabicItShowsTheArabicNamesAndTextsAndKeepsTheFiguresLeftToRight() => InCulture("ar", () =>
    {
        var page = Render();

        page.Find("#rp-company-name").TextContent.ShouldBe("دار النيل");
        page.Find("#rp-tile-cash h3").TextContent.ShouldBe("النقدية");
        page.Find("#rp-tile-receivables .rp-tile-detail").TextContent.ShouldBe("متأخر 740.00 EGP");
        page.Find("#rp-tile-payables .rp-tile-nodata").TextContent.ShouldBe("لا توجد بيانات بعد");
        page.Find("#rp-tile-cash .rp-tile-value").GetAttribute("dir").ShouldBe("ltr");
        page.Find("#rp-tiles-note").TextContent.ShouldContain("تحتاج إلى صلاحيتك");
        page.Markup.ShouldNotContain("No data yet");
    });

    [Fact]
    public void TheCompanyPickerListsTheCompaniesOfMasterData()
    {
        var page = Render();

        page.FindAll("#rp-company option").Select(o => o.GetAttribute("value")).ShouldBe(["HQ"]);
    }
}
