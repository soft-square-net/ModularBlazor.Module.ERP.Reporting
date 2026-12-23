using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.CashAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PayrollAggregate;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Payroll;

/// <summary>One department's totals in <c>erp-payroll.run-posted.v1</c>. Never a person's pay. <c>UnitId</c> is null for employees with no department.</summary>
public sealed record DepartmentTotals(
    Guid? UnitId, string? Path, int Headcount, decimal Gross, decimal EmployerInsurance, decimal EmployeeInsurance, decimal IncomeTax, decimal Deductions, decimal NetPay);

/// <summary><c>erp-payroll.run-posted.v1</c>: a run Finance booked. <c>Version</c> is Payroll's send number; a later send of the same month replaces an earlier one.</summary>
public sealed record RunPosted(string CompanyCode, int Year, int Month, string Currency, string EntryNumber, int Version, IReadOnlyList<DepartmentTotals>? Departments);

/// <summary>
/// Keeps the month's totals per department. A newer send changes the rows in place (a department the send no longer has is set to zero); an older or repeated send
/// changes nothing, however late it arrives. The platform saves with the inbox row, so the handler never saves (a new row goes through the repository, as in the other copies).
/// It also gives the cash flow forecast a run it has no copy of (a run booked before this module subscribed, whose posting request is gone): Payroll's pay date is the month end and the
/// net pay due is the sum of the departments' net pay. That copy has attempt 0, so any real posting request replaces it; a run the forecast already holds is left alone.
/// </summary>
public sealed class RunPostedHandler(IRepository<PayrollCostRow> rows, IRepository<PayrollRunCopy> runs) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<RunPosted>();
        var company = Rules.Code(e.CompanyCode);
        if (company.Length == 0 || e.Year is < 2000 or > 2100 || e.Month is < 1 or > 12 || e.Departments is null) return;

        await EnsureRunAsync(company, e, ct);
        var held = (await rows.ListAsync(new PayrollCostRowsOfMonthSpec(company, e.Year, e.Month), ct)).ToDictionary(r => r.DepartmentKey);
        if (held.Values.Any(r => r.SourceVersion >= e.Version)) return; // an older or repeated send: every send writes all the month's rows with its own version
        var sent = new HashSet<string>();
        foreach (var d in e.Departments)
        {
            var key = PayrollCostRow.KeyOf(d.UnitId);
            if (!sent.Add(key)) continue; // two entries for one department: the first counts
            if (held.TryGetValue(key, out var row))
                row.Apply(d.Path, e.Currency, d.Headcount, d.Gross, d.EmployerInsurance, d.EmployeeInsurance, d.IncomeTax, d.Deductions, d.NetPay, e.Version);
            else
                await rows.AddAsync(PayrollCostRow.Create(company, e.Year, e.Month, key, d.Path, e.Currency, d.Headcount, d.Gross, d.EmployerInsurance, d.EmployeeInsurance, d.IncomeTax,
                    d.Deductions, d.NetPay, e.Version), ct);
        }
        foreach (var (key, row) in held.Where(h => !sent.Contains(h.Key)))
            row.Apply(row.DepartmentPath, e.Currency, 0, 0, 0, 0, 0, 0, 0, e.Version);
    }

    private async Task EnsureRunAsync(string company, RunPosted e, CancellationToken ct)
    {
        var id = $"{company}-{e.Year}-{e.Month:00}"; // Payroll's own id of the run, as in its posting request
        if (await runs.FirstOrDefaultAsync(new PayrollRunByIdSpec(company, id), ct) is not null) return;
        var date = new DateOnly(e.Year, e.Month, 1).AddMonths(1).AddDays(-1);
        await runs.AddAsync(PayrollRunCopy.Create(company, id, date, (e.Departments ?? []).Sum(d => d.NetPay), e.Currency, 0), ct);
    }
}
