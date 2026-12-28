namespace ModularBlazor.Module.ERP.Reporting.Core.BankReconciliationAggregate;

/// <summary>
/// One bank statement as Finance last told us its reconciliation stands (<c>erp-finance.bank-reconciled.v1</c>): signed off, or reopened and not signed again. For the Bank tile of the company.
/// Dates and amounts only: never who signed, nor a reason or a note. A newer send (by Finance's statement version) replaces it; an older or repeated one is ignored.
/// </summary>
public sealed class BankReconciliationRow : AggregateRoot<int>, ITenantOwned
{
    private BankReconciliationRow() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public int StatementId { get; private set; }
    public string BankAccountCode { get; private set; } = "";
    public DateOnly FromDate { get; private set; }
    public DateOnly ToDate { get; private set; }
    public decimal ClosingBalance { get; private set; }

    /// <summary>What the books and the bank differed by when it was signed; zero when they agreed.</summary>
    public decimal Difference { get; private set; }

    public bool Signed { get; private set; }

    /// <summary>Finance's version of the statement: the newest send wins.</summary>
    public int SourceVersion { get; private set; }

    public static BankReconciliationRow Create(string companyCode, int statementId, string bankAccountCode, DateOnly from, DateOnly to, decimal closing, decimal difference, bool signed, int version)
    {
        var row = new BankReconciliationRow { CompanyCode = Rules.Code(companyCode), StatementId = statementId, SourceVersion = -1 };
        row.Apply(bankAccountCode, from, to, closing, difference, signed, version);
        return row;
    }

    public bool Apply(string bankAccountCode, DateOnly from, DateOnly to, decimal closing, decimal difference, bool signed, int version)
    {
        if (version <= SourceVersion) return false;
        (BankAccountCode, FromDate, ToDate, ClosingBalance, Difference, Signed, SourceVersion) = (Rules.Code(bankAccountCode), from, to, closing, difference, signed, version);
        return true;
    }
}

public sealed class BankReconciliationRowByKeySpec : SingleResultSpecification<BankReconciliationRow>
{
    public BankReconciliationRowByKeySpec(string company, int statementId) => Query.Where(r => r.CompanyCode == company && r.StatementId == statementId);
}

public sealed class BankReconciliationRowsOfCompanySpec : Specification<BankReconciliationRow>
{
    public BankReconciliationRowsOfCompanySpec(string company) => Query.Where(r => r.CompanyCode == company).AsNoTracking();
}
