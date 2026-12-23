using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Security;
using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.Reporting.Core.CashAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PayrollAggregate;
using ModularBlazor.Module.ERP.Reporting.Infrastructure.Data;
using ModularBlazor.Module.ERP.Reporting.UseCases;
using ModularBlazor.Module.ERP.Reporting.UseCases.Cash;
using ModularBlazor.Module.ERP.Reporting.UseCases.Companies;
using ModularBlazor.Module.ERP.Reporting.UseCases.Payroll;

namespace ModularBlazor.Module.ERP.Reporting.IntegrationTests.Data;

/// <summary>The payroll cost report end to end on PostgreSQL: run-posted events through the real handler into the copy, then the query and the Excel file.</summary>
public sealed class PayrollCostTests(PostgreSqlDatabase database) : IClassFixture<PostgreSqlDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly Guid Press = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Sales = Guid.Parse("22222222-2222-2222-2222-222222222222");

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

    private async Task<ReportingDbContext> TenantAsync(string tenant, params (string Code, string Currency)[] companies)
    {
        var context = database.For(tenant);
        foreach (var (code, currency) in companies.Length == 0 ? [("HQ", "EGP")] : companies)
            context.Add(CompanyCopy.Create(code, "Nile Press", "دار النيل", currency, true, 1));
        await context.SaveChangesAsync(Ct);
        return context;
    }

    private static DepartmentTotals Dept(Guid? unit, string? path, int headcount, decimal gross, decimal employer, decimal net = 0m) => new(unit, path, headcount, gross, employer, 0m, 0m, 0m, net);

    private static RunPosted Run(int month, int version, string currency, string company, params DepartmentTotals[] departments) =>
        new(company, 2027, month, currency, "JV-1", version, departments);

    /// <summary>Feeds events through the real handler, saving as the platform does with the inbox row.</summary>
    private static async Task Hear(ReportingDbContext context, params RunPosted[] events)
    {
        foreach (var e in events)
        {
            var envelope = new IntegrationEnvelope(Guid.NewGuid(), ReportingEvents.PayrollRunPosted, "copy", "x", DateTimeOffset.UnixEpoch, "test", "erp-payroll",
                System.Text.Json.JsonSerializer.SerializeToElement(e, IntegrationEnvelope.JsonOptions));
            await new RunPostedHandler(new EfRepository<PayrollCostRow>(context), new EfRepository<PayrollRunCopy>(context)).HandleAsync(envelope, Ct);
            await context.SaveChangesAsync(Ct);
        }
    }

    private sealed class Names(params (string Id, string En, string Ar)[] units) : IUnitNames
    {
        public Task<IReadOnlyDictionary<string, UnitName>> NamesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyDictionary<string, UnitName>>(units.ToDictionary(u => u.Id, u => new UnitName(u.En, u.Ar)));
    }

    private static PayrollCostService Service(ReportingDbContext context, IAccessScopes? access = null, IUnitNames? names = null) =>
        new(new CompanyAccess(new CompanyDirectory(new EfRepository<CompanyCopy>(context), new NoCompanies()), access ?? new Access(AccessScope.Tenant)),
            new EfRepository<PayrollCostRow>(context), names ?? new Names(), new Clock());

    private static async Task<PayrollCostReportDto> Report(ReportingDbContext context, string group = "department", string company = "HQ") =>
        (await Service(context).BuildAsync(company, null, null, group, ReportingPermissions.Read, Ct)).Value;

    [Fact]
    public async Task ARunPostedMakesOneRowPerDepartmentAndTheReportAddsThemUp()
    {
        await using var context = await TenantAsync("pc1");
        await Hear(context,
            Run(5, 1, "EGP", "HQ", Dept(Press, "/hq/press", 3, 30000m, 5625m, 24000m), Dept(null, null, 1, 9000m, 1687.5m, 7500m)),
            Run(6, 1, "EGP", "HQ", Dept(Press, "/hq/press", 4, 40000m, 7500m, 32000m)));

        var byDepartment = await Report(context);

        byDepartment.Rows.Select(r => (r.NameEn, r.Headcount, r.Gross, r.TotalCost)).ShouldBe([("/hq/press", 4, 70000m, 83125m), ("No department", 0, 9000m, 10687.5m)]);
        (byDepartment.Totals.Gross, byDepartment.Totals.NetPay, byDepartment.Totals.Headcount, byDepartment.LatestMonth).ShouldBe((79000m, 63500m, 4, "2027-06"));
        var byMonth = await Report(context, "month");
        byMonth.Rows.Select(r => (r.Key, r.Headcount, r.TotalCost)).ShouldBe([("2027-05", 4, 46312.5m), ("2027-06", 4, 47500m)]);
    }

    [Fact]
    public async Task TheReportNamesADepartmentFromOrganizationAndFallsBackToItsPath()
    {
        await using var context = await TenantAsync("pc11");
        await Hear(context, Run(5, 1, "EGP", "HQ", Dept(Press, "/hq/press", 3, 30000m, 5625m, 24000m), Dept(Sales, "/hq/sales", 2, 20000m, 3750m, 16000m)));

        var named = (await Service(context, names: new Names((Press.ToString("D"), "Press desk", "مكتب الصحافة"))).BuildAsync("HQ", null, null, "department", ReportingPermissions.Read, Ct)).Value;

        named.Rows.Select(r => (r.NameEn, r.NameAr)).ShouldBe([("Press desk", "مكتب الصحافة"), ("/hq/sales", "/hq/sales")]);
    }

    [Fact]
    public async Task ANewerSendReplacesTheMonthAndADepartmentItNoLongerHasGoesToZero()
    {
        await using var context = await TenantAsync("pc2");
        await Hear(context,
            Run(5, 1, "EGP", "HQ", Dept(Press, "/hq/press", 3, 30000m, 5625m), Dept(Sales, "/hq/sales", 2, 20000m, 3750m)),
            Run(5, 2, "EGP", "HQ", Dept(Press, "/hq/press", 3, 31000m, 5812.5m)));

        var r = await Report(context);

        r.Rows.Select(x => (x.NameEn, x.Gross)).ShouldBe([("/hq/press", 31000m), ("/hq/sales", 0m)]);
        (await context.Set<PayrollCostRow>().CountAsync(Ct)).ShouldBe(2);
    }

    [Fact]
    public async Task AnOlderOrRepeatedSendChangesNothingWhateverTheArrivalOrder()
    {
        await using var context = await TenantAsync("pc3");
        var second = Run(5, 2, "EGP", "HQ", Dept(Press, "/hq/press", 3, 31000m, 0m));
        await Hear(context, second, Run(5, 1, "EGP", "HQ", Dept(Press, "/hq/press", 9, 1m, 0m), Dept(Sales, "/hq/sales", 9, 1m, 0m)), second);

        var r = await Report(context);

        r.Rows.ShouldHaveSingleItem().Gross.ShouldBe(31000m);
        (await context.Set<PayrollCostRow>().CountAsync(Ct)).ShouldBe(1); // the older send's other department did not appear
    }

    [Fact]
    public async Task OtherCurrencyRunsAreCountedNotListedAndCompaniesAreKeptApart()
    {
        await using var context = await TenantAsync("pc4", ("HQ", "EGP"), ("BR", "EGP"));
        await Hear(context,
            Run(5, 1, "EGP", "HQ", Dept(Press, "/hq/press", 3, 1000m, 0m)), Run(6, 1, "USD", "HQ", Dept(Press, "/hq/press", 3, 777m, 0m)),
            Run(5, 1, "EGP", "br", Dept(Sales, "/br/sales", 2, 500m, 0m)));

        var hq = await Report(context);
        var br = await Report(context, company: "BR");

        (hq.Totals.Gross, hq.OtherCurrencyRuns).ShouldBe((1000m, 1));
        (br.Totals.Gross, br.Rows.Single().NameEn).ShouldBe((500m, "/br/sales"));
    }

    [Fact]
    public async Task APostedEventWithoutDepartmentsOrWithABadMonthIsIgnored()
    {
        await using var context = await TenantAsync("pc5");
        var bad = new IntegrationEnvelope(Guid.NewGuid(), ReportingEvents.PayrollRunPosted, "copy", "x", DateTimeOffset.UnixEpoch, "test", "erp-payroll",
            System.Text.Json.JsonSerializer.SerializeToElement(new { companyCode = "HQ", year = 2027, month = 13, currency = "EGP", entryNumber = "J", version = 1, departments = new[] { Dept(Press, "/p", 1, 1m, 0m) } }, IntegrationEnvelope.JsonOptions));
        await new RunPostedHandler(new EfRepository<PayrollCostRow>(context), new EfRepository<PayrollRunCopy>(context)).HandleAsync(bad, Ct);
        await Hear(context, new RunPosted("HQ", 2027, 5, "EGP", "J", 1, null));

        (await context.Set<PayrollCostRow>().CountAsync(Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task ARunBookedBeforeTheForecastSubscribedGivesItsNetPayOnTheMonthEndAndARealPostingRequestReplacesIt()
    {
        await using var context = await TenantAsync("pc9");
        await Hear(context, Run(5, 1, "EGP", "HQ", Dept(Press, "/hq/press", 3, 30000m, 0m, 24000m), Dept(null, null, 1, 9000m, 0m, 7500m)));

        var copy = await context.Set<PayrollRunCopy>().AsNoTracking().SingleAsync(Ct);
        (copy.DocumentId, copy.Date, copy.NetPay, copy.Currency, copy.Attempt).ShouldBe(("HQ-2027-05", new DateOnly(2027, 5, 31), 31500m, "EGP", 0));

        // a second send of the month, or the real request, never adds a second copy; the request replaces the derived one
        await Hear(context, Run(5, 2, "EGP", "HQ", Dept(Press, "/hq/press", 3, 30000m, 0m, 24000m)));
        var request = new IntegrationEnvelope(Guid.NewGuid(), ReportingEvents.PayrollPostingRequested, "copy", "x", DateTimeOffset.UnixEpoch, "test", "erp-payroll",
            System.Text.Json.JsonSerializer.SerializeToElement(new PayrollPostingRequested(new PayrollDocumentRef("erp-payroll", "payroll-run", "HQ-2027-05", 1), "HQ", new DateOnly(2027, 5, 31), "EGP",
                [new PayrollPostingLine("net-pay-due", 24100m)]), IntegrationEnvelope.JsonOptions));
        await new PayrollPostingHandler(new EfRepository<PayrollRunCopy>(context)).HandleAsync(request, Ct);
        await context.SaveChangesAsync(Ct);
        context.ChangeTracker.Clear();

        var after = await context.Set<PayrollRunCopy>().AsNoTracking().SingleAsync(Ct);
        (after.NetPay, after.Attempt).ShouldBe((24100m, 1));
    }

    [Fact]
    public async Task APostingRequestHeldAlreadyIsNotTouchedByARunPosted()
    {
        await using var context = await TenantAsync("pc10");
        context.Add(PayrollRunCopy.Create("HQ", "HQ-2027-05", new DateOnly(2027, 5, 31), 24100m, "EGP", 3));
        await context.SaveChangesAsync(Ct);

        await Hear(context, Run(5, 1, "EGP", "HQ", Dept(Press, "/hq/press", 3, 30000m, 0m, 99999m)));

        var copy = await context.Set<PayrollRunCopy>().AsNoTracking().SingleAsync(Ct);
        (copy.NetPay, copy.Attempt).ShouldBe((24100m, 3));
    }

    [Fact]
    public async Task AUserWithAGrantForOneCompanyOnlyIsRefusedTheOtherAndThePeriodIsChecked()
    {
        await using var context = await TenantAsync("pc6", ("HQ", "EGP"), ("BR", "EGP"));
        var access = new Access("company:HQ");

        (await Service(context, access).BuildAsync("HQ", null, null, null, ReportingPermissions.Read, Ct)).IsSuccess.ShouldBeTrue();
        (await Service(context, access).BuildAsync("BR", null, null, null, ReportingPermissions.Read, Ct)).Status.ShouldBe(ResultStatus.Forbidden);
        (await Service(context, new Access()).BuildAsync("BR", null, null, null, ReportingPermissions.Export, Ct)).Status.ShouldBe(ResultStatus.Forbidden);
        (await Service(context).BuildAsync("NOPE", null, null, null, ReportingPermissions.Read, Ct)).Status.ShouldBe(ResultStatus.NotFound);
        (await Service(context).BuildAsync("HQ", null, null, "item", ReportingPermissions.Read, Ct)).Status.ShouldBe(ResultStatus.Invalid);
        (await Service(context).BuildAsync("HQ", new DateOnly(2027, 5, 1), new DateOnly(2027, 4, 1), null, ReportingPermissions.Read, Ct)).Status.ShouldBe(ResultStatus.Invalid);
    }

    [Fact]
    public async Task TheExportHasTheSameFiguresNeedsTheExportPermissionAndHasAnArabicWorkbook()
    {
        await using var context = await TenantAsync("pc7");
        await Hear(context, Run(5, 1, "EGP", "HQ", Dept(Press, "/hq/press", 3, 30000m, 5625m, 24000m)), Run(6, 1, "USD", "HQ", Dept(Press, "/hq/press", 3, 1m, 0m)));
        var handler = new ExportPayrollCostHandler(Service(context));

        var file = await handler.Handle(new ExportPayrollCostQuery("HQ", null, null, null, false), Ct);

        file.IsSuccess.ShouldBeTrue();
        file.Value.FileName.ShouldBe("payroll-cost-HQ-department.xlsx");
        var sheets = ReadWorkbook(file.Value.Content);
        sheets.Keys.ShouldBe(["Payroll cost", "Months"]);
        var rows = sheets["Payroll cost"];
        rows[0][0].ShouldBe("Payroll cost by department - HQ - EGP");
        rows[5].ShouldBe(["Department", "Headcount", "Gross pay", "Employer insurance", "Total cost", "Employee insurance", "Income tax", "Deductions", "Net pay"]);
        rows[6].ShouldBe(["/hq/press", "3", "30000", "5625", "35625", "0", "0", "0", "24000"]);
        rows[7].ShouldBe(["Total", "3", "30000", "5625", "35625", "0", "0", "0", "24000"]);
        rows.ShouldContain(r => r.Length == 1 && r[0] == "1 months of runs in other currencies are left out.");

        var arabic = await handler.Handle(new ExportPayrollCostQuery("HQ", null, null, null, true), Ct);
        ReadWorkbook(arabic.Value.Content).Keys.ShouldBe(["تكلفة الرواتب", "الأشهر"]);
        (await new ExportPayrollCostHandler(Service(context, new Access())).Handle(new ExportPayrollCostQuery("HQ", null, null, null, false), Ct)).Status.ShouldBe(ResultStatus.Forbidden);
    }

    private static Dictionary<string, List<string[]>> ReadWorkbook(byte[] bytes)
    {
        using var zip = new ZipArchive(new MemoryStream(bytes));
        XNamespace main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var names = XDocument.Load(zip.GetEntry("xl/workbook.xml")!.Open()).Descendants(main + "sheet").Select(s => (string)s.Attribute("name")!).ToList();
        var result = new Dictionary<string, List<string[]>>();
        for (var i = 0; i < names.Count; i++)
        {
            var sheet = XDocument.Load(zip.GetEntry($"xl/worksheets/sheet{i + 1}.xml")!.Open());
            result[names[i]] = [.. sheet.Descendants(main + "row").Where(r => r.HasElements).Select(r => r.Elements(main + "c")
                .Select(c => c.Element(main + "v")?.Value is { } v ? decimal.Parse(v, CultureInfo.InvariantCulture).ToString("0.##", CultureInfo.InvariantCulture) : c.Descendants(main + "t").FirstOrDefault()?.Value ?? "").ToArray())];
        }
        return result;
    }
}
