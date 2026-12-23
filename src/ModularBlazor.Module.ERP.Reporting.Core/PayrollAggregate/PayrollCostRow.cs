namespace ModularBlazor.Module.ERP.Reporting.Core.PayrollAggregate;

/// <summary>
/// One department's payroll totals for one month, from <c>erp-payroll.run-posted.v1</c>: totals only, never a person's pay. One row per (company, year, month,
/// department); <c>DepartmentKey</c> is the Organization unit id, or empty for employees with no department. The row keeps the version (Payroll's send number) it
/// was made from, so a later send replaces it in place and an older one changes nothing. A department that a later send no longer has is set to zero by that send.
/// </summary>
public sealed class PayrollCostRow : AggregateRoot<int>, ITenantOwned
{
    private PayrollCostRow() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public int Year { get; private set; }
    public int Month { get; private set; }

    /// <summary>The department's unit id as text, or "" for no department.</summary>
    public string DepartmentKey { get; private set; } = "";

    public string? DepartmentPath { get; private set; }
    public string Currency { get; private set; } = "";
    public int Headcount { get; private set; }
    public decimal Gross { get; private set; }
    public decimal EmployerInsurance { get; private set; }
    public decimal EmployeeInsurance { get; private set; }
    public decimal IncomeTax { get; private set; }
    public decimal Deductions { get; private set; }
    public decimal NetPay { get; private set; }
    public int SourceVersion { get; private set; }

    /// <summary>What the month costs the company: gross pay plus the employer's insurance share.</summary>
    public decimal TotalCost => Gross + EmployerInsurance;

    public static string KeyOf(Guid? unitId) => unitId is { } id && id != Guid.Empty ? id.ToString("D") : "";

    public static PayrollCostRow Create(
        string companyCode, int year, int month, string departmentKey, string? departmentPath, string currency, int headcount, decimal gross, decimal employerInsurance,
        decimal employeeInsurance, decimal incomeTax, decimal deductions, decimal netPay, int version)
    {
        var row = new PayrollCostRow { CompanyCode = Rules.Code(companyCode), Year = year, Month = month, DepartmentKey = departmentKey ?? "", SourceVersion = -1 };
        row.Apply(departmentPath, currency, headcount, gross, employerInsurance, employeeInsurance, incomeTax, deductions, netPay, version);
        return row;
    }

    /// <returns>False when the version is not newer than the row's.</returns>
    public bool Apply(
        string? departmentPath, string currency, int headcount, decimal gross, decimal employerInsurance, decimal employeeInsurance, decimal incomeTax, decimal deductions,
        decimal netPay, int version)
    {
        if (version <= SourceVersion) return false;
        (DepartmentPath, Currency, Headcount, Gross, EmployerInsurance, EmployeeInsurance, IncomeTax, Deductions, NetPay, SourceVersion) =
            (Rules.Text(departmentPath, 500), Rules.Code(currency), headcount, gross, employerInsurance, employeeInsurance, incomeTax, deductions, netPay, version);
        return true;
    }
}

public sealed class PayrollCostRowsOfMonthSpec : Specification<PayrollCostRow>
{
    public PayrollCostRowsOfMonthSpec(string company, int year, int month) => Query.Where(r => r.CompanyCode == company && r.Year == year && r.Month == month);
}

/// <summary>Every row of the company (the dashboard looks for the latest month with a run).</summary>
public sealed class PayrollCostRowsOfCompanyAllSpec : Specification<PayrollCostRow>
{
    public PayrollCostRowsOfCompanyAllSpec(string company) => Query.Where(r => r.CompanyCode == company).AsNoTracking();
}

/// <summary>Rows of months that overlap the period (the first month of the range to the last), as (year * 12 + month) so the range is one comparison.</summary>
public sealed class PayrollCostRowsOfCompanySpec : Specification<PayrollCostRow>
{
    public PayrollCostRowsOfCompanySpec(string company, DateOnly from, DateOnly to)
    {
        var first = from.Year * 12 + from.Month;
        var last = to.Year * 12 + to.Month;
        Query.Where(r => r.CompanyCode == company && r.Year * 12 + r.Month >= first && r.Year * 12 + r.Month <= last).AsNoTracking();
    }
}
