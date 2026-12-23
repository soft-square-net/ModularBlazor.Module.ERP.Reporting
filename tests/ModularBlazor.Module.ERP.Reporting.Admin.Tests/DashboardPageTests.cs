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
    public void InEnglishItShowsTheCompanyAndTheEmptyState() => InCulture("en", () =>
    {
        var page = Render();

        page.Find("#rp-company-name").TextContent.ShouldBe("Nile Press");
        page.Find("#rp-company-code").TextContent.ShouldBe("HQ");
        page.Find("#rp-currency").TextContent.ShouldBe("EGP");
        page.Find("#rp-generated").TextContent.ShouldBe("2027-03-15 09:00 UTC");
        page.Find("#rp-empty").TextContent.ShouldContain("No dashboard figures yet");
        page.Find("#rp-link-sales").GetAttribute("href").ShouldBe("erp-reporting/sales");
        page.Find("#rp-link-cash").GetAttribute("href").ShouldBe("erp-reporting/cash-flow");
        page.FindAll("#rp-tiles").Count.ShouldBe(0);
    });

    [Fact]
    public void InArabicItShowsTheArabicNameAndTheTranslatedEmptyState() => InCulture("ar", () =>
    {
        var page = Render();

        page.Find("#rp-company-name").TextContent.ShouldBe("دار النيل");
        page.Find("#rp-empty").TextContent.ShouldContain("لا توجد أرقام في لوحة المتابعة بعد");
        page.Markup.ShouldNotContain("No dashboard figures yet");
    });

    [Fact]
    public void TheCompanyPickerListsTheCompaniesOfMasterData()
    {
        var page = Render();

        page.FindAll("#rp-company option").Select(o => o.GetAttribute("value")).ShouldBe(["HQ"]);
    }
}
