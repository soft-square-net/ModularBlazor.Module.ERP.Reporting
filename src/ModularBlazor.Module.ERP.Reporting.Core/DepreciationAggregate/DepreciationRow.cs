namespace ModularBlazor.Module.ERP.Reporting.Core.DepreciationAggregate;

/// <summary>
/// One asset class's depreciation for one month, from <c>erp-fixedassets.depreciation-posted.v1</c>: totals only, never an asset's own figures. One row per (company, year, month,
/// class). The row keeps the version (FixedAssets' send number) it was made from, so a later send replaces it in place and an older or repeated one changes nothing.
/// A class that a later send no longer has is set to zero by that send.
/// </summary>
public sealed class DepreciationRow : AggregateRoot<int>, ITenantOwned
{
    private DepreciationRow() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public int Year { get; private set; }
    public int Month { get; private set; }
    public string ClassCode { get; private set; } = "";
    public string Currency { get; private set; } = "";
    public int Assets { get; private set; }
    public decimal Amount { get; private set; }
    public string EntryNumber { get; private set; } = "";
    public int SourceVersion { get; private set; }

    public static DepreciationRow Create(string companyCode, int year, int month, string classCode, string currency, int assets, decimal amount, string entryNumber, int version)
    {
        var row = new DepreciationRow { CompanyCode = Rules.Code(companyCode), Year = year, Month = month, ClassCode = Rules.Code(classCode), SourceVersion = -1 };
        row.Apply(currency, assets, amount, entryNumber, version);
        return row;
    }

    /// <returns>False when the version is not newer than the row's.</returns>
    public bool Apply(string currency, int assets, decimal amount, string entryNumber, int version)
    {
        if (version <= SourceVersion) return false;
        (Currency, Assets, Amount, EntryNumber, SourceVersion) = (Rules.Code(currency), assets, amount, Rules.Text(entryNumber, 50) ?? "", version);
        return true;
    }
}

public sealed class DepreciationRowsOfMonthSpec : Specification<DepreciationRow>
{
    public DepreciationRowsOfMonthSpec(string company, int year, int month) => Query.Where(r => r.CompanyCode == company && r.Year == year && r.Month == month);
}

public sealed class DepreciationRowsOfCompanySpec : Specification<DepreciationRow>
{
    public DepreciationRowsOfCompanySpec(string company) => Query.Where(r => r.CompanyCode == company).AsNoTracking();
}
