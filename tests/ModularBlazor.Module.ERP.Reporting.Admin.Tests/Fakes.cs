using System.Net;
using System.Text;
using Microsoft.Extensions.Localization;
using soft.square.net.ModularBlazor.Abstractions.MudTail;
using soft.square.net.ModularBlazor.Abstractions.Shell;
using soft.square.net.Share.All.Localization;

namespace ModularBlazor.Module.ERP.Reporting.Admin.Tests;

/// <summary>What every component test registers: the module's texts through the platform's own localizer, a fake API.</summary>
public abstract class ReportingTestContext : BunitContext
{
    protected FakeApi Api { get; } = new();

    protected ReportingTestContext()
    {
        // The host's localizer: each assembly's embedded i18n/{culture}.json, keys are the English texts.
        Services.AddSingleton<IStringLocalizerFactory>(new EmbeddedJsonStringLocalizerFactory());
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(Api) { BaseAddress = new Uri("http://localhost/") });
        Services.AddSingleton(factory);
        Services.AddScoped<MudTailRuntime>();
        JSInterop.Mode = JSRuntimeMode.Loose;
        ComponentFactories.AddStub<PageHeader>();
    }

    /// <summary>Runs <paramref name="test"/> with the UI in <paramref name="culture"/>, as a user who chose that language.</summary>
    protected static void InCulture(string culture, Action test)
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            test();
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }
}

/// <summary>The module's API, answered from memory; every call is recorded.</summary>
public sealed class FakeApi : HttpMessageHandler
{
    public List<(string Method, string Path)> Calls { get; } = [];

    /// <summary>The query strings of the calls, in order.</summary>
    public List<string> Queries { get; } = [];

    public Dictionary<string, string> Answers { get; } = new()
    {
        ["/api/erp-masterdata/companies"] = """
            [ { "code": "HQ", "nameEn": "Nile Press", "nameAr": "دار النيل", "baseCurrency": "EGP" } ]
            """,
        ["/api/erp-reporting/dashboard/HQ"] = """
            { "companyCode": "HQ", "nameEn": "Nile Press", "nameAr": "دار النيل", "baseCurrency": "EGP", "generatedAt": "2027-03-15T09:00:00+00:00", "tiles": [
              { "code": "cash", "titleEn": "Cash", "titleAr": "النقدية", "value": "10,400.00 EGP", "drillTo": "erp-reporting/cash-flow", "hasData": true, "detailEn": "Bank balance of 1 account(s)", "detailAr": "رصيد البنك في 1 حساب" },
              { "code": "receivables", "titleEn": "Receivables", "titleAr": "المستحق على العملاء", "value": "740.00 EGP", "drillTo": "erp-finance/ageing", "hasData": true, "detailEn": "Overdue 740.00 EGP", "detailAr": "متأخر 740.00 EGP" },
              { "code": "payables", "titleEn": "Payables", "titleAr": "المستحق للموردين", "value": "-", "drillTo": "erp-finance/ageing", "hasData": false, "detailEn": "No bill has been posted yet.", "detailAr": "لم تُرحَّل فواتير موردين بعد." },
              { "code": "sales", "titleEn": "Sales this month", "titleAr": "مبيعات هذا الشهر", "value": "300.00 EGP", "drillTo": "erp-reporting/sales", "hasData": true, "detailEn": "Margin 222.00 EGP (74.0%)", "detailAr": "الهامش 222.00 EGP (74.0%)" },
              { "code": "stock", "titleEn": "Stock value", "titleAr": "قيمة المخزون", "value": "1,000.00 EGP", "drillTo": "erp-inventory/stock-value", "hasData": true, "detailEn": "1 stock document(s)", "detailAr": "1 مستند مخزون" },
              { "code": "payroll", "titleEn": "Payroll cost", "titleAr": "تكلفة الرواتب", "value": "7,125.00 EGP", "drillTo": "erp-reporting/payroll-cost", "hasData": true, "detailEn": "2027-02, 1 employee(s)", "detailAr": "2027-02، 1 موظف" },
              { "code": "pipeline", "titleEn": "Pipeline", "titleAr": "فرص المبيعات", "value": "10,000.00 EGP", "drillTo": "erp-crm/opportunities", "hasData": true, "detailEn": "Weighted 2,500.00 EGP, 1 open deal(s)", "detailAr": "موزون 2,500.00 EGP، 1 صفقة مفتوحة" } ] }
            """,
        ["/api/erp-reporting/sales/HQ"] = """
            {
              "companyCode": "HQ", "currency": "EGP", "from": "2027-01-01", "to": "2027-03-15", "group": "customer",
              "rows": [
                { "key": "C1", "nameEn": "Delta Books", "nameAr": "دلتا للكتب", "revenue": 1200.5, "quantity": 12, "cost": 700, "margin": 500.5, "marginPercent": 41.7 },
                { "key": "~unassigned", "nameEn": "Unassigned", "nameAr": "غير محدد", "revenue": 0, "quantity": 0, "cost": 50, "margin": -50, "marginPercent": null }
              ],
              "totals": { "key": "", "nameEn": "Total", "nameAr": "الإجمالي", "revenue": 1200.5, "quantity": 12, "cost": 750, "margin": 450.5, "marginPercent": 37.5 },
              "months": [ { "key": "2027-02", "nameEn": "2027-02", "nameAr": "2027-02", "revenue": 1200.5, "quantity": 12, "cost": 700, "margin": 500.5, "marginPercent": 41.7 } ],
              "otherCurrencyDocuments": 2, "unassignedCostLines": 3, "generatedAt": "2027-03-15T09:00:00+00:00"
            }
            """,
        ["/api/erp-reporting/cash-flow/HQ"] = """
            {
              "companyCode": "HQ", "currency": "EGP", "asOf": "2027-06-15", "horizonEnd": "2027-09-13", "openingBalance": 10000, "bankAccounts": 1,
              "overdue": { "receipts": 300, "payments": 80, "receiptDocuments": 2, "paymentDocuments": 1 },
              "weeks": [ { "number": 1, "from": "2027-06-15", "to": "2027-06-21", "receipts": 1200.5, "payments": 0, "payroll": 0, "net": 0, "closingBalance": 1000, "payrollProjected": false },{ "number": 2, "from": "2027-06-22", "to": "2027-06-28", "receipts": 0, "payments": 0, "payroll": 0, "net": 0, "closingBalance": -250.75, "payrollProjected": false },{ "number": 3, "from": "2027-06-29", "to": "2027-06-01", "receipts": 0, "payments": 0, "payroll": 900, "net": 0, "closingBalance": 1000, "payrollProjected": true },{ "number": 4, "from": "2027-06-01", "to": "2027-06-01", "receipts": 0, "payments": 0, "payroll": 0, "net": 0, "closingBalance": 1000, "payrollProjected": false },{ "number": 5, "from": "2027-06-01", "to": "2027-06-01", "receipts": 0, "payments": 0, "payroll": 0, "net": 0, "closingBalance": 1000, "payrollProjected": false },{ "number": 6, "from": "2027-06-01", "to": "2027-06-01", "receipts": 0, "payments": 0, "payroll": 0, "net": 0, "closingBalance": 1000, "payrollProjected": false },{ "number": 7, "from": "2027-06-01", "to": "2027-06-01", "receipts": 0, "payments": 0, "payroll": 0, "net": 0, "closingBalance": 1000, "payrollProjected": false },{ "number": 8, "from": "2027-06-01", "to": "2027-06-01", "receipts": 0, "payments": 0, "payroll": 0, "net": 0, "closingBalance": 1000, "payrollProjected": false },{ "number": 9, "from": "2027-06-01", "to": "2027-06-01", "receipts": 0, "payments": 0, "payroll": 0, "net": 0, "closingBalance": 1000, "payrollProjected": false },{ "number": 10, "from": "2027-06-01", "to": "2027-06-01", "receipts": 0, "payments": 0, "payroll": 0, "net": 0, "closingBalance": 1000, "payrollProjected": false },{ "number": 11, "from": "2027-06-01", "to": "2027-06-01", "receipts": 0, "payments": 0, "payroll": 0, "net": 0, "closingBalance": 1000, "payrollProjected": false },{ "number": 12, "from": "2027-06-01", "to": "2027-06-01", "receipts": 0, "payments": 0, "payroll": 0, "net": 0, "closingBalance": 1000, "payrollProjected": false },{ "number": 13, "from": "2027-06-01", "to": "2027-06-01", "receipts": 0, "payments": 0, "payroll": 0, "net": 0, "closingBalance": 1000, "payrollProjected": false } ],
              "totals": { "receipts": 1200.5, "payments": 0, "payroll": 900, "net": 300.5, "closingBalance": 1000 },
              "lowestBalance": -250.75, "lowestWeek": 2, "lowestIsNegative": true,
              "otherCurrencyDocuments": 4, "otherCurrencyPayrollRuns": 1, "laterDocuments": 5, "laterReceipts": 10, "laterPayments": 20,
              "projectedPayrollMonths": 2, "projectedPayrollAmount": 900, "projectedFromRun": "HQ-2027-06", "generatedAt": "2027-06-15T09:00:00+00:00"
            }
            """,
        ["/api/erp-reporting/payroll-cost/HQ"] = """
            {
              "companyCode": "HQ", "currency": "EGP", "from": "2027-01-01", "to": "2027-06-15", "group": "department", "latestMonth": "2027-06",
              "rows": [
                { "key": "u1", "nameEn": "/hq/press", "nameAr": "/hq/press", "headcount": 4, "gross": 40000, "employerInsurance": 7500, "totalCost": 47500, "employeeInsurance": 4400, "incomeTax": 3000.5, "deductions": 300, "netPay": 32299.5 }
              ],
              "totals": { "key": "", "nameEn": "Total", "nameAr": "الإجمالي", "headcount": 4, "gross": 40000, "employerInsurance": 7500, "totalCost": 47500, "employeeInsurance": 4400, "incomeTax": 3000.5, "deductions": 300, "netPay": 32000 },
              "months": [ { "key": "2027-06", "nameEn": "2027-06", "nameAr": "2027-06", "headcount": 4, "gross": 40000, "employerInsurance": 7500, "totalCost": 47500, "employeeInsurance": 4400, "incomeTax": 3000.5, "deductions": 300, "netPay": 32299.5 } ],
              "otherCurrencyRuns": 1, "generatedAt": "2027-06-15T09:00:00+00:00"
            }
            """,
        ["/api/erp-reporting/payroll-cost/HQ/export"] = """
            { "fileName": "payroll-cost-HQ-department.xlsx", "content": "UEs=" }
            """,
        ["/api/erp-reporting/cash-flow/HQ/export"] = """
            { "fileName": "cash-flow-HQ.xlsx", "content": "UEs=" }
            """,
        ["/api/erp-reporting/sales/HQ/export"] = """
            { "fileName": "sales-HQ-customer.xlsx", "content": "UEs=" }
            """,
    };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath.TrimEnd('/');
        Calls.Add((request.Method.Method, path));
        Queries.Add(request.RequestUri.Query);
        return Task.FromResult(Answers.TryGetValue(path, out var json)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") }
            : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
