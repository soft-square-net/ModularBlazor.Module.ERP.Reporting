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
using ModularBlazor.Module.ERP.Reporting.Infrastructure.Data;
using ModularBlazor.Module.ERP.Reporting.UseCases;
using ModularBlazor.Module.ERP.Reporting.UseCases.Cash;
using ModularBlazor.Module.ERP.Reporting.UseCases.Companies;

namespace ModularBlazor.Module.ERP.Reporting.IntegrationTests.Data;

/// <summary>
/// The cash flow forecast end to end on PostgreSQL: events through the real handlers into the copies, then the query and the Excel file.
/// Events arrive in any order and more than once; the forecast must not care.
/// </summary>
public sealed class CashFlowTests(PostgreSqlDatabase database) : IClassFixture<PostgreSqlDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Today is Tuesday 2027-06-15: the weeks run to 2027-09-13; month ends inside: 30 June, 31 July, 31 August.
    private static readonly DateOnly Today = new(2027, 6, 15);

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

    /// <summary>An event to feed through its handler.</summary>
    private sealed record Ev(string Type, object Data);

    private static Ev Bank(string code, string ledger, bool active = true, int version = 1, string company = "HQ") =>
        new(ReportingEvents.BankAccountChanged, new BankAccountChanged(company, code, code + " bank", "بنك " + code, ledger, active, version));

    private static Ev Journal(string number, string company = "HQ", params (string Account, decimal Debit, decimal Credit)[] lines) =>
        new(ReportingEvents.JournalPosted, new JournalPosted(company, number, [.. lines.Select(l => new JournalPostedLine(l.Account, l.Debit, l.Credit))]));

    private static Ev Invoice(string number, int dueIn, decimal gross, string kind = "invoice", string currency = "EGP", string? original = null, string company = "HQ") =>
        new(ReportingEvents.SalesPosted, new SalesDuePosted(company, kind, number, Today.AddDays(dueIn), "C1", currency, gross, original, "Delta", "دلتا"));

    private static Ev Bill(string number, int dueIn, decimal gross, string kind = "bill", string currency = "EGP", string? original = null, string company = "HQ") =>
        new(ReportingEvents.PurchasePosted, new PurchaseDuePosted(company, kind, number, Today.AddDays(dueIn), "S1", currency, gross, original));

    private static Ev Treasury(string kind, string number, string company = "HQ", params (string Document, decimal Amount)[] allocations) =>
        new(ReportingEvents.TreasuryPosted, new TreasuryDonePosted(company, kind, number, [.. allocations.Select(a => new TreasuryAllocation(a.Document, a.Amount))]));

    private static Ev Payroll(string id, DateOnly date, decimal net, int attempt = 1, string currency = "EGP", string module = "erp-payroll", string type = "payroll-run", string company = "HQ") =>
        new(ReportingEvents.PayrollPostingRequested, new PayrollPostingRequested(new PayrollDocumentRef(module, type, id, attempt), company, date, currency,
            [new("salary-expense", net + 100m), new("net-pay-due", net), new("income-tax-due", 100m)]));

    private static async Task Handle(ReportingDbContext context, params Ev[] events)
    {
        foreach (var e in events)
        {
            // The platform saves with the inbox row; the test saves in its place.
            IIntegrationEventHandler[] handlers = e.Type switch
            {
                ReportingEvents.BankAccountChanged => [new BankAccountChangedHandler(new EfRepository<BankAccountCopy>(context))],
                ReportingEvents.JournalPosted => [new JournalPostedHandler(new EfRepository<JournalEntryMark>(context), new EfRepository<LedgerBalance>(context))],
                ReportingEvents.SalesPosted => [new SalesDueHandler(new EfRepository<OpenItemRow>(context))],
                ReportingEvents.PurchasePosted => [new PurchaseDueHandler(new EfRepository<OpenItemRow>(context))],
                ReportingEvents.TreasuryPosted => [new TreasuryPostedHandler(new EfRepository<SettlementRow>(context))],
                ReportingEvents.PayrollPostingRequested => [new PayrollPostingHandler(new EfRepository<PayrollRunCopy>(context))],
                _ => throw new ArgumentException(e.Type)
            };
            foreach (var handler in handlers) await handler.HandleAsync(Envelope(e.Type, e.Data), Ct);
            await context.SaveChangesAsync(Ct);
        }
    }

    private static CashFlowService Service(ReportingDbContext context, IAccessScopes? access = null) =>
        new(new CompanyAccess(new CompanyDirectory(new EfRepository<CompanyCopy>(context), new NoCompanies()), access ?? new Access(AccessScope.Tenant)),
            new EfRepository<BankAccountCopy>(context), new EfRepository<LedgerBalance>(context), new EfRepository<OpenItemRow>(context),
            new EfRepository<SettlementRow>(context), new EfRepository<PayrollRunCopy>(context), new Clock());

    private static async Task<CashFlowDto> Forecast(ReportingDbContext context, string company = "HQ", DateOnly? asOf = null) =>
        (await Service(context).BuildAsync(company, asOf, ReportingPermissions.Read, Ct)).Value;

    /// <summary>A bank account on ledger 1101 holding 10,000.</summary>
    private static Ev[] Funded() => [Bank("B1", "1101"), Journal("J-1", "HQ", ("1101", 12000m, 0m), ("3000", 0m, 12000m)), Journal("J-2", "HQ", ("1101", 0m, 2000m), ("5000", 2000m, 0m))];

    [Fact]
    public async Task AnInvoicePartlyReceiptedLeavesTheOpenRestOnItsDueDate()
    {
        await using var context = await TenantAsync("cf1");
        await Handle(context, [.. Funded(), Invoice("INV-1", 10, 1000m), Treasury("receipt", "RC-1", "HQ", ("INV-1", 400m))]);

        var f = await Forecast(context);

        f.OpeningBalance.ShouldBe(10000m);
        f.Weeks[1].Receipts.ShouldBe(600m); // 10 days on is the second week
        f.Totals.Receipts.ShouldBe(600m);
        f.Weeks[1].ClosingBalance.ShouldBe(10600m);
        f.BankAccounts.ShouldBe(1);
    }

    [Fact]
    public async Task WhatIsPastDueGoesToTheOverdueBucketAndIsCountedInWeekOne()
    {
        await using var context = await TenantAsync("cf2");
        await Handle(context, Invoice("INV-1", -5, 300m), Invoice("INV-2", 2, 100m), Bill("BILL-1", -40, 80m));

        var f = await Forecast(context);

        (f.Overdue.Receipts, f.Overdue.Payments, f.Overdue.ReceiptDocuments, f.Overdue.PaymentDocuments).ShouldBe((300m, 80m, 1, 1));
        (f.Weeks[0].Receipts, f.Weeks[0].Payments, f.Weeks[0].Net).ShouldBe((400m, 80m, 320m));
    }

    [Fact]
    public async Task ABillAndItsPaymentNetOut()
    {
        await using var context = await TenantAsync("cf3");
        await Handle(context, Bill("BILL-1", 20, 500m), Bill("BILL-2", 20, 200m), Treasury("payment", "PY-1", "HQ", ("BILL-1", 500m)));

        var f = await Forecast(context);

        f.Totals.Payments.ShouldBe(200m);
        f.Weeks[2].Payments.ShouldBe(200m);
    }

    [Fact]
    public async Task TheSameJournalEntryTwiceCountsOnceAndTheSameReceiptToo()
    {
        await using var context = await TenantAsync("cf4");
        var journal = Journal("J-1", "HQ", ("1101", 500m, 0m), ("1101", 0m, 100m), ("4000", 0m, 400m));

        await Handle(context, Bank("B1", "1101"), journal, journal, Invoice("INV-1", 3, 100m), Treasury("receipt", "RC-1", "HQ", ("INV-1", 30m)), Treasury("receipt", "RC-1", "HQ", ("INV-1", 30m)));

        (await context.JournalEntries.CountAsync(Ct)).ShouldBe(1);
        (await context.LedgerBalances.CountAsync(Ct)).ShouldBe(2); // 1101 and 4000: two lines of 1101 in one entry make one row
        (await context.Settlements.CountAsync(Ct)).ShouldBe(1);
        var f = await Forecast(context);
        f.OpeningBalance.ShouldBe(400m);
        f.Totals.Receipts.ShouldBe(70m);
    }

    [Fact]
    public async Task ABankAccountTakesOnlyANewerVersionAndAnInactiveOneIsNotCounted()
    {
        await using var context = await TenantAsync("cf5");
        await Handle(context, Journal("J-1", "HQ", ("1101", 900m, 0m), ("1102", 50m, 0m)), Bank("B1", "1101", version: 2), Bank("B1", "9999", version: 1), Bank("B2", "1102"), Bank("B2", "1102", active: false, version: 2));

        var f = await Forecast(context);

        (await context.BankAccounts.CountAsync(Ct)).ShouldBe(2);
        (f.OpeningBalance, f.BankAccounts).ShouldBe((900m, 1));
    }

    [Fact]
    public async Task EventsArrivingInReverseOrderGiveTheSameForecast()
    {
        Ev[] events =
        [
            .. Funded(), Invoice("INV-1", 10, 1000m), Invoice("CN-1", 3, 150m, "credit-note", original: "INV-1"), Treasury("receipt", "RC-1", "HQ", ("INV-1", 400m)),
            Bill("BILL-1", 5, 700m), Treasury("payment", "PY-1", "HQ", ("BILL-1", 200m)), Payroll("HQ-2027-06", new DateOnly(2027, 6, 30), 900m, attempt: 1),
            Payroll("HQ-2027-06", new DateOnly(2027, 6, 30), 950m, attempt: 2)
        ];
        await using var forward = await TenantAsync("cf6a");
        await using var backward = await TenantAsync("cf6b");
        await Handle(forward, events);
        await Handle(backward, [.. events.Reverse()]);

        var a = await Forecast(forward);
        var b = await Forecast(backward);

        a.Weeks.ShouldBe(b.Weeks);
        (a.OpeningBalance, a.Totals, a.Overdue, a.LowestBalance, a.LowestWeek).ShouldBe((b.OpeningBalance, b.Totals, b.Overdue, b.LowestBalance, b.LowestWeek));
        a.OpeningBalance.ShouldBe(10000m);
        a.Weeks[1].Receipts.ShouldBe(450m); // 1000 less the receipt 400 less the credit note 150
        a.Weeks[0].Payments.ShouldBe(500m);
        a.Weeks[2].Payroll.ShouldBe(950m); // the latest attempt of the run
    }

    [Fact]
    public async Task PayrollKnownIsOnItsDateAndTheLatestRunIsProjectedOnMonthEndsWithNoRun()
    {
        await using var context = await TenantAsync("cf7");
        await Handle(context,
            Payroll("HQ-2027-05", new DateOnly(2027, 5, 31), 800m), // in the past: not forecast, but it is what is projected if it is the latest
            Payroll("HQ-2027-06", new DateOnly(2027, 6, 30), 900m),
            Payroll("HQ-2027-06", new DateOnly(2027, 6, 30), 999m, attempt: 1), // the same attempt again changes nothing
            Payroll("HQ-2027-07", new DateOnly(2027, 7, 31), 1000m, module: "erp-hr"), // another module's request
            Payroll("HQ-2027-07", new DateOnly(2027, 7, 31), 1000m, type: "bonus-run")); // another document type

        var f = await Forecast(context);

        (await context.PayrollRuns.CountAsync(Ct)).ShouldBe(2);
        f.Weeks.Where(w => w.Payroll != 0m).Select(w => (w.Number, w.Payroll, w.PayrollProjected)).ShouldBe([(3, 900m, false), (7, 900m, true), (12, 900m, true)]);
        (f.ProjectedPayrollMonths, f.ProjectedFromRun).ShouldBe((2, "HQ-2027-06"));
    }

    [Fact]
    public async Task DocumentsAndPayrollInOtherCurrenciesAreLeftOutAndCounted()
    {
        await using var context = await TenantAsync("cf8");
        await Handle(context, Invoice("INV-1", 5, 100m), Invoice("INV-2", 5, 70m, currency: "USD"), Bill("BILL-1", 5, 9m, currency: "EUR"), Payroll("HQ-2027-06", new DateOnly(2027, 6, 30), 900m, currency: "USD"));

        var f = await Forecast(context);

        f.Totals.Receipts.ShouldBe(100m);
        f.Totals.Payments.ShouldBe(0m);
        (f.OtherCurrencyDocuments, f.OtherCurrencyPayrollRuns, f.ProjectedPayrollMonths).ShouldBe((2, 1, 0));
    }

    [Fact]
    public async Task CompaniesOfOneTenantDoNotMixAndTenantsDoNotSeeEachOther()
    {
        await using (var other = await TenantAsync("cf9b"))
            await Handle(other, Bank("B1", "1101"), Journal("J-1", "HQ", ("1101", 5m, 0m)), Invoice("INV-1", 3, 5m));
        await using var context = await TenantAsync("cf9", ("HQ", "EGP"), ("BR", "EGP"));
        await Handle(context, Bank("B1", "1101"), Journal("J-1", "HQ", ("1101", 100m, 0m)), Invoice("INV-1", 3, 100m),
            Bank("B1", "1101", company: "BR"), Journal("J-1", "BR", ("1101", 7m, 0m)), Invoice("INV-1", 3, 7m, company: "BR"), Treasury("receipt", "RC-1", "BR", ("INV-1", 7m)), Payroll("BR-2027-06", new DateOnly(2027, 6, 30), 3m, company: "BR"));

        var hq = await Forecast(context);
        var br = await Forecast(context, "br");

        (hq.OpeningBalance, hq.Totals.Receipts, hq.Totals.Payroll).ShouldBe((100m, 100m, 0m));
        (br.OpeningBalance, br.Totals.Receipts, br.ProjectedPayrollMonths).ShouldBe((7m, 0m, 2));
    }

    [Fact]
    public async Task AUserWithAGrantForOneCompanyOnlyIsRefusedTheOtherAndTheAsOfDateIsChecked()
    {
        await using var context = await TenantAsync("cf10", ("HQ", "EGP"), ("BR", "EGP"));
        var access = new Access("company:HQ");

        (await Service(context, access).BuildAsync("HQ", null, ReportingPermissions.Read, Ct)).IsSuccess.ShouldBeTrue();
        (await Service(context, access).BuildAsync("BR", null, ReportingPermissions.Read, Ct)).Status.ShouldBe(ResultStatus.Forbidden);
        (await Service(context, new Access()).BuildAsync("BR", null, ReportingPermissions.Export, Ct)).Status.ShouldBe(ResultStatus.Forbidden);
        (await Service(context).BuildAsync("NOPE", null, ReportingPermissions.Read, Ct)).Status.ShouldBe(ResultStatus.NotFound);
        (await Service(context).BuildAsync("HQ", Today.AddDays(31), ReportingPermissions.Read, Ct)).Status.ShouldBe(ResultStatus.Invalid);
        (await Service(context).BuildAsync("HQ", Today.AddDays(-31), ReportingPermissions.Read, Ct)).Status.ShouldBe(ResultStatus.Invalid);
        (await Service(context).BuildAsync("HQ", Today.AddDays(-30), ReportingPermissions.Read, Ct)).Value.AsOf.ShouldBe(Today.AddDays(-30));
    }

    [Fact]
    public async Task ExportNeedsTheExportPermissionOfTheCompanyAndIsTheSameFigures()
    {
        await using var context = await TenantAsync("cf11");
        await Handle(context, [.. Funded(), Invoice("INV-1", -3, 250m), Invoice("INV-2", 9, 1000m), Bill("BILL-1", 9, 4000m), Invoice("INV-3", 9, 1m, currency: "USD"), Payroll("HQ-2027-05", new DateOnly(2027, 5, 31), 800m)]);
        var handler = new ExportCashFlowHandler(Service(context));

        var file = await handler.Handle(new ExportCashFlowQuery("HQ", null, false), Ct);

        file.IsSuccess.ShouldBeTrue();
        file.Value.FileName.ShouldBe("cash-flow-HQ.xlsx");
        var sheets = ReadWorkbook(file.Value.Content);
        sheets.Keys.ShouldBe(["Cash flow"]);
        var rows = sheets["Cash flow"];
        rows[0][0].ShouldBe("Cash flow forecast, 13 weeks - HQ - EGP");
        rows[3].ShouldBe(["Period", "2027-06-15 .. 2027-09-13"]);
        rows[4].ShouldBe(["Opening balance", "10000"]);
        rows[5].ShouldBe(["Generated at (UTC)", "2027-06-15 09:00"]);
        rows[6].ShouldBe(["Week", "From", "To", "Receipts", "Payments", "Payroll", "Net", "Closing balance"]);
        rows[7].ShouldBe(["Overdue (counted in week 1)", "", "", "250", "0", "", "", ""]);
        rows[8].ShouldBe(["1", "2027-06-15", "2027-06-21", "250", "0", "0", "250", "10250"]);
        rows[9].ShouldBe(["2", "2027-06-22", "2027-06-28", "1000", "4000", "0", "-3000", "7250"]);
        rows[10][0].ShouldBe("3 (payroll projected)");
        rows[21].ShouldBe(["Total", "", "", "1250", "4000", "2400", "-5150", "4850"]);
        rows.ShouldContain(r => r.Length > 1 && r[0] == "Lowest closing balance" && r[1] == "4850" && r[3] == "12");
        rows.ShouldContain(r => r.Length == 1 && r[0] == "1 documents in other currencies are left out.");
        rows.ShouldContain(r => r.Length == 1 && r[0].StartsWith("1 overdue documents"));

        var arabic = await handler.Handle(new ExportCashFlowQuery("HQ", null, true), Ct);
        ReadWorkbook(arabic.Value.Content).Keys.ShouldBe(["التدفق النقدي"]);

        var denied = await new ExportCashFlowHandler(Service(context, new Access())).Handle(new ExportCashFlowQuery("HQ", null, false), Ct);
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
