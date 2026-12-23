namespace ModularBlazor.Module.ERP.Reporting.Core.ExpenseAggregate;

/// <summary>
/// One expense category's total of one booked claim, from <c>erp-expenses.claim-posted.v1</c>: totals only, never a line, a description or the employee. One row per (company, claim, category).
/// The row keeps the version (Expenses' send number) it was made from, so a later send replaces it in place and an older or repeated one changes nothing; a category a later send no longer has is set to zero.
/// </summary>
public sealed class ExpenseRow : AggregateRoot<int>, ITenantOwned
{
    private ExpenseRow() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public int ClaimId { get; private set; }
    public string CategoryCode { get; private set; } = "";
    public DateOnly Date { get; private set; }
    public string Currency { get; private set; } = "";
    public decimal Amount { get; private set; }
    public string EntryNumber { get; private set; } = "";
    public int SourceVersion { get; private set; }

    public static ExpenseRow Create(string companyCode, int claimId, string categoryCode, DateOnly date, string currency, decimal amount, string entryNumber, int version)
    {
        var row = new ExpenseRow { CompanyCode = Rules.Code(companyCode), ClaimId = claimId, CategoryCode = Rules.Code(categoryCode), SourceVersion = -1 };
        row.Apply(date, currency, amount, entryNumber, version);
        return row;
    }

    /// <returns>False when the version is not newer than the row's.</returns>
    public bool Apply(DateOnly date, string currency, decimal amount, string entryNumber, int version)
    {
        if (version <= SourceVersion) return false;
        (Date, Currency, Amount, EntryNumber, SourceVersion) = (date, Rules.Code(currency), amount, Rules.Text(entryNumber, 50) ?? "", version);
        return true;
    }
}

public sealed class ExpenseRowsOfClaimSpec : Specification<ExpenseRow>
{
    public ExpenseRowsOfClaimSpec(string company, int claimId) => Query.Where(r => r.CompanyCode == company && r.ClaimId == claimId);
}

public sealed class ExpenseRowsOfCompanySpec : Specification<ExpenseRow>
{
    public ExpenseRowsOfCompanySpec(string company) => Query.Where(r => r.CompanyCode == company).AsNoTracking();
}
