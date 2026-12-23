using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Security;
using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.Reporting.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.SalesAggregate;
using ModularBlazor.Module.ERP.Reporting.Infrastructure.Data;
using ModularBlazor.Module.ERP.Reporting.UseCases;
using ModularBlazor.Module.ERP.Reporting.UseCases.Companies;
using ModularBlazor.Module.ERP.Reporting.UseCases.Sales;

namespace ModularBlazor.Module.ERP.Reporting.IntegrationTests.Data;

/// <summary>
/// The sales report end to end on PostgreSQL: events through the real handlers into the copies, then the query and the Excel file.
/// Events arrive in any order and more than once; the figures must not care.
/// </summary>
public sealed class SalesReportTests(PostgreSqlDatabase database) : IClassFixture<PostgreSqlDatabase>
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

    /// <summary>The caller holds each permission in the listed scopes ("tenant" covers every company).</summary>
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

    private static IntegrationEnvelope Envelope<T>(string type, T data) =>
        new(Guid.NewGuid(), type, "copy", "x", DateTimeOffset.UnixEpoch, "test", "erp",
            System.Text.Json.JsonSerializer.SerializeToElement(data, IntegrationEnvelope.JsonOptions));

    private async Task<ReportingDbContext> TenantAsync(string tenant, params (string Code, string Currency)[] companies)
    {
        var context = database.For(tenant);
        foreach (var (code, currency) in companies.Length == 0 ? [("HQ", "EGP")] : companies)
            context.Add(CompanyCopy.Create(code, "Nile Press", "دار النيل", currency, true, 1));
        await context.SaveChangesAsync(Ct);
        return context;
    }

    private static async Task Handle<T>(ReportingDbContext context, string type, T data)
    {
        // The platform saves with the inbox row; the test saves in its place.
        IIntegrationEventHandler handler = type switch
        {
            ReportingEvents.SalesPosted => new SalesPostedHandler(new EfRepository<SaleRow>(context)),
            ReportingEvents.OrderDelivery => new OrderDeliveryHandler(new EfRepository<DeliveryCostRow>(context)),
            ReportingEvents.StockPosted => new StockPostedHandler(new EfRepository<StockDocumentCopy>(context)),
            ReportingEvents.SalesOrderChanged => new OrderChangedHandler(new EfRepository<OrderCustomerCopy>(context)),
            ReportingEvents.ItemChanged => new ItemChangedHandler(new EfRepository<ItemCopy>(context)),
            _ => throw new ArgumentException(type)
        };
        await handler.HandleAsync(Envelope(type, data), Ct);
        await context.SaveChangesAsync(Ct);
    }

    private static SalesReportService Service(ReportingDbContext context, IAccessScopes? access = null) =>
        new(new CompanyAccess(new CompanyDirectory(new EfRepository<CompanyCopy>(context), new NoCompanies()), access ?? new Access(AccessScope.Tenant)),
            new EfRepository<SaleRow>(context), new EfRepository<DeliveryCostRow>(context), new EfRepository<StockDocumentCopy>(context),
            new EfRepository<OrderCustomerCopy>(context), new EfRepository<ItemCopy>(context), new Clock());

    private static Task<Result<SalesReportDto>> Report(ReportingDbContext context, string group = "customer", string company = "HQ", string from = "2027-01-01", string to = "2027-12-31", IAccessScopes? access = null) =>
        Service(context, access).BuildAsync(company, DateOnly.Parse(from), DateOnly.Parse(to), group, ReportingPermissions.Read, Ct);

    private static SalesPosted Invoice(string number, string date, string party, string kind = "invoice", string currency = "EGP", string company = "HQ", params SalesPostedLine[] lines) =>
        new(company, kind, number, DateOnly.Parse(date), party, currency, lines.Sum(l => l.Net), 0m, lines.Sum(l => l.Net), lines, party + " Co", "شركة " + party);

    private static SalesPostedLine Line(string? item, decimal quantity, decimal net, int n = 1) => new(n, item, quantity, net);

    [Fact]
    public async Task AnInvoiceAndACreditNoteNetOut()
    {
        await using var context = await TenantAsync("sr1");
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-1", "2027-02-01", "C1", lines: Line("A", 10m, 1000m)));
        await Handle(context, ReportingEvents.SalesPosted, Invoice("CN-1", "2027-02-10", "C1", "credit-note", lines: Line("A", 2m, 300m)));

        var report = (await Report(context)).Value;

        var row = report.Rows.ShouldHaveSingleItem();
        (row.Key, row.NameEn, row.NameAr, row.Revenue, row.Quantity).ShouldBe(("C1", "C1 Co", "شركة C1", 700m, 8m));
        report.Totals.Revenue.ShouldBe(700m);
    }

    [Fact]
    public async Task TheSameDocumentTwiceIsRecordedOnce()
    {
        await using var context = await TenantAsync("sr2");
        var invoice = Invoice("INV-1", "2027-02-01", "C1", lines: [Line("A", 1m, 100m), Line("B", 1m, 50m, 2)]);

        await Handle(context, ReportingEvents.SalesPosted, invoice);
        await Handle(context, ReportingEvents.SalesPosted, invoice);

        (await context.SaleRows.CountAsync(Ct)).ShouldBe(2);
        (await Report(context)).Value.Totals.Revenue.ShouldBe(150m);
    }

    [Fact]
    public async Task ADocumentWithNoLinesIsOneRowUnderNoItem()
    {
        await using var context = await TenantAsync("sr3");
        await Handle(context, ReportingEvents.SalesPosted, new SalesPosted("HQ", "invoice", "INV-9", new DateOnly(2027, 3, 1), "C1", "EGP", 80m, 0m, 80m));
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-1", "2027-03-02", "C1", lines: Line(null, 0m, 20m)));

        var report = (await Report(context, "item")).Value;

        var row = report.Rows.ShouldHaveSingleItem();
        (row.Key, row.Revenue).ShouldBe((SalesReport.NoItem, 100m));
    }

    [Fact]
    public async Task ADeliveryBeforeItsOrderAndStockDateIsUnassignedAndResolvesWhenTheyArrive()
    {
        await using var context = await TenantAsync("sr4");
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-1", "2027-02-01", "C1", lines: Line("A", 10m, 1000m)));
        await Handle(context, ReportingEvents.OrderDelivery, new OrderDeliveryPosted("HQ", "SO-1", "ST-1", null, [new(1, "A", 10m, 60m)]));

        var before = (await Report(context)).Value;
        before.Rows.Select(r => (r.Key, r.Cost)).ShouldBe([("C1", 0m), (SalesReport.Unassigned, 600m)]);
        before.UnassignedCostLines.ShouldBe(1);
        before.Totals.Cost.ShouldBe(600m);

        await Handle(context, ReportingEvents.StockPosted, new StockPosted("HQ", "Issue", "ST-1", new DateOnly(2027, 2, 5)));
        var dated = (await Report(context)).Value;
        dated.Rows.Select(r => (r.Key, r.Cost)).ShouldBe([("C1", 0m), (SalesReport.Unassigned, 600m)]);
        dated.UnassignedCostLines.ShouldBe(1);

        await Handle(context, ReportingEvents.SalesOrderChanged, new OrderChanged("HQ", "SO-1", "C1", 1));
        var after = (await Report(context)).Value;
        var row = after.Rows.ShouldHaveSingleItem();
        (row.Key, row.Revenue, row.Cost, row.Margin, row.MarginPercent).ShouldBe(("C1", 1000m, 600m, 400m, 40.0m));
        after.UnassignedCostLines.ShouldBe(0);
        after.Months.ShouldHaveSingleItem().Key.ShouldBe("2027-02");
    }

    [Fact]
    public async Task TheOrderCopyTakesOnlyANewerVersionAndTheStockDocumentOnlyOnce()
    {
        await using var context = await TenantAsync("sr5");
        await Handle(context, ReportingEvents.SalesOrderChanged, new OrderChanged("HQ", "SO-1", "C1", 2));
        await Handle(context, ReportingEvents.SalesOrderChanged, new OrderChanged("HQ", "SO-1", "C9", 1));
        await Handle(context, ReportingEvents.StockPosted, new StockPosted("HQ", "Issue", "ST-1", new DateOnly(2027, 2, 5)));
        await Handle(context, ReportingEvents.StockPosted, new StockPosted("HQ", "Issue", "ST-1", new DateOnly(2027, 9, 9)));
        await Handle(context, ReportingEvents.ItemChanged, new ItemChanged("a", "Paper", "ورق", 2));
        await Handle(context, ReportingEvents.ItemChanged, new ItemChanged("A", "Old", "قديم", 1));

        (await context.OrderCustomers.SingleAsync(Ct)).CustomerCode.ShouldBe("C1");
        (await context.StockDocuments.SingleAsync(Ct)).Date.ShouldBe(new DateOnly(2027, 2, 5));
        (await context.Items.SingleAsync(Ct)).NameEn.ShouldBe("Paper");
    }

    [Fact]
    public async Task AReversalWithNegativeQuantitiesReducesTheCost()
    {
        await using var context = await TenantAsync("sr6");
        await Handle(context, ReportingEvents.SalesOrderChanged, new OrderChanged("HQ", "SO-1", "C1", 1));
        await Handle(context, ReportingEvents.StockPosted, new StockPosted("HQ", "Issue", "ST-1", new DateOnly(2027, 2, 5)));
        await Handle(context, ReportingEvents.StockPosted, new StockPosted("HQ", "Receipt", "ST-2", new DateOnly(2027, 2, 6)));
        await Handle(context, ReportingEvents.OrderDelivery, new OrderDeliveryPosted("HQ", "SO-1", "ST-1", null, [new(1, "A", 10m, 5m)]));
        await Handle(context, ReportingEvents.OrderDelivery, new OrderDeliveryPosted("HQ", "SO-1", "ST-2", "ST-1", [new(1, "A", -4m, 5m)]));
        await Handle(context, ReportingEvents.OrderDelivery, new OrderDeliveryPosted("HQ", "SO-1", "ST-2", "ST-1", [new(1, "A", -4m, 5m)]));

        var report = (await Report(context)).Value;

        report.Rows.ShouldHaveSingleItem().Cost.ShouldBe(30m);
    }

    [Fact]
    public async Task DocumentsInOtherCurrenciesAreLeftOutAndCounted()
    {
        await using var context = await TenantAsync("sr7");
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-1", "2027-02-01", "C1", lines: Line("A", 1m, 100m)));
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-2", "2027-02-02", "C1", currency: "USD", lines: [Line("A", 1m, 7m), Line("B", 1m, 3m, 2)]));
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-3", "2027-02-03", "C2", currency: "EUR", lines: Line("A", 1m, 9m)));

        var report = (await Report(context)).Value;

        report.Totals.Revenue.ShouldBe(100m);
        report.OtherCurrencyDocuments.ShouldBe(2);
    }

    [Fact]
    public async Task ThePeriodFiltersSalesAndTheDefaultIsTheYearSoFar()
    {
        await using var context = await TenantAsync("sr8");
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-1", "2026-12-31", "C1", lines: Line("A", 1m, 1m)));
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-2", "2027-01-01", "C1", lines: Line("A", 1m, 10m)));
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-3", "2027-06-15", "C1", lines: Line("A", 1m, 100m)));
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-4", "2027-06-16", "C1", lines: Line("A", 1m, 1000m)));

        var narrow = (await Report(context, from: "2027-01-01", to: "2027-01-31")).Value;
        var byDefault = (await Service(context).BuildAsync("HQ", null, null, null, ReportingPermissions.Read, Ct)).Value;

        narrow.Totals.Revenue.ShouldBe(10m);
        (byDefault.From, byDefault.To, byDefault.Group, byDefault.Totals.Revenue).ShouldBe((new DateOnly(2027, 1, 1), new DateOnly(2027, 6, 15), "customer", 110m));
    }

    [Fact]
    public async Task ABackwardsPeriodAFivePlusYearPeriodAndAnUnknownGroupAreInvalid()
    {
        await using var context = await TenantAsync("sr9");

        (await Report(context, from: "2027-03-01", to: "2027-02-01")).Status.ShouldBe(ResultStatus.Invalid);
        (await Report(context, from: "2020-01-01", to: "2025-01-02")).Status.ShouldBe(ResultStatus.Invalid);
        (await Report(context, "week")).Status.ShouldBe(ResultStatus.Invalid);
    }

    [Fact]
    public async Task CompaniesOfOneTenantDoNotMixAndTenantsDoNotSeeEachOther()
    {
        await using (var other = await TenantAsync("sr10b"))
            await Handle(other, ReportingEvents.SalesPosted, Invoice("INV-1", "2027-02-01", "C1", lines: Line("A", 1m, 5m)));
        await using var context = await TenantAsync("sr10", ("HQ", "EGP"), ("BR", "EGP"));
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-1", "2027-02-01", "C1", lines: Line("A", 1m, 100m)));
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-1", "2027-02-01", "C1", company: "BR", lines: Line("A", 1m, 7m)));
        await Handle(context, ReportingEvents.OrderDelivery, new OrderDeliveryPosted("BR", "SO-1", "ST-1", null, [new(1, "A", 1m, 3m)]));

        var hq = (await Report(context)).Value;
        var br = (await Report(context, company: "br")).Value;

        (hq.Totals.Revenue, hq.Totals.Cost).ShouldBe((100m, 0m));
        (br.Totals.Revenue, br.Totals.Cost).ShouldBe((7m, 3m));
    }

    [Fact]
    public async Task AUserWithAGrantForOneCompanyOnlyIsRefusedTheOther()
    {
        await using var context = await TenantAsync("sr11", ("HQ", "EGP"), ("BR", "EGP"));
        var access = new Access("company:HQ");

        (await Report(context, access: access)).IsSuccess.ShouldBeTrue();
        (await Report(context, company: "BR", access: access)).Status.ShouldBe(ResultStatus.Forbidden);
        (await Report(context, company: "BR", access: new Access())).Status.ShouldBe(ResultStatus.Forbidden);
        (await Report(context, company: "NOPE")).Status.ShouldBe(ResultStatus.NotFound);
    }

    [Fact]
    public async Task ExportNeedsTheExportPermissionOfTheCompanyAndIsTheSameFigures()
    {
        await using var context = await TenantAsync("sr12");
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-1", "2027-02-01", "C1", lines: Line("A", 10m, 1000m)));
        await Handle(context, ReportingEvents.SalesPosted, Invoice("INV-2", "2027-02-01", "C1", currency: "USD", lines: Line("A", 1m, 5m)));
        var read = Service(context, new Access(AccessScope.Tenant));
        var handler = new ExportSalesHandler(read);

        var file = await handler.Handle(new ExportSalesQuery("HQ", new DateOnly(2027, 1, 1), new DateOnly(2027, 12, 31), "customer", false), Ct);

        file.IsSuccess.ShouldBeTrue();
        file.Value.FileName.ShouldBe("sales-HQ-customer.xlsx");
        var sheets = ReadWorkbook(file.Value.Content);
        sheets.Keys.ShouldBe(["Sales", "Months"]);
        var sales = sheets["Sales"];
        sales[0][0].ShouldBe("Sales by customer - HQ - EGP");
        sales[1].ShouldBe(["Company", "HQ"]);
        sales[3].ShouldBe(["Period", "2027-01-01 .. 2027-12-31"]);
        sales[4].ShouldBe(["Generated at (UTC)", "2027-06-15 09:00"]);
        sales[5].ShouldBe(["Customer", "Code", "Revenue", "Quantity", "Cost of goods sold", "Margin", "Margin (%)"]);
        sales[6].ShouldBe(["C1 Co", "C1", "1000", "10", "0", "1000", "100"]);
        sales[7].ShouldBe(["Total", "", "1000", "10", "0", "1000", "100"]);
        sales.Last().ShouldBe(["1 documents in other currencies are left out."]);
        sheets["Months"].Last().ShouldBe(["2027-02", "2027-02", "1000", "10", "0", "1000", "100"]);

        var arabic = await handler.Handle(new ExportSalesQuery("HQ", null, null, "item", true), Ct);
        ReadWorkbook(arabic.Value.Content).Keys.ShouldBe(["المبيعات", "الأشهر"]);

        var denied = await new ExportSalesHandler(Service(context, new Access())).Handle(new ExportSalesQuery("HQ", null, null, null, false), Ct);
        denied.Status.ShouldBe(ResultStatus.Forbidden);
    }

    /// <summary>The workbook read back: sheet name to rows of cell texts (numbers as the file holds them).</summary>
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
