namespace ModularBlazor.Module.ERP.Reporting.Core.TaxReturnAggregate;

/// <summary>
/// One filed VAT return as Tax last told us (<c>erp-tax.return-filed.v1</c>), for the Tax tile of the company: its latest revision of a period, with its totals in the company's currency.
/// Totals only: never a box, a document or a party. A newer send replaces it; an older or repeated one is ignored.
/// </summary>
public sealed class TaxReturnRow : AggregateRoot<int>, ITenantOwned
{
    private TaxReturnRow() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public int Year { get; private set; }
    public int Period { get; private set; }
    public string Frequency { get; private set; } = "";
    public DateOnly Start { get; private set; }
    public DateOnly End { get; private set; }
    public int Revision { get; private set; }
    public string Status { get; private set; } = "";
    public decimal Output { get; private set; }
    public decimal Input { get; private set; }
    public decimal Payable { get; private set; }
    public decimal CarriedOut { get; private set; }

    /// <summary>When Tax filed it (UTC ticks): the newest send wins.</summary>
    public long SourceVersion { get; private set; }

    public static TaxReturnRow Create(string companyCode, int year, int period, string frequency, DateOnly start, DateOnly end, int revision, string status, decimal output, decimal input, decimal payable, decimal carriedOut, long version)
    {
        var row = new TaxReturnRow { CompanyCode = Rules.Code(companyCode), Year = year, Period = period, SourceVersion = -1 };
        row.Apply(frequency, start, end, revision, status, output, input, payable, carriedOut, version);
        return row;
    }

    public bool Apply(string frequency, DateOnly start, DateOnly end, int revision, string status, decimal output, decimal input, decimal payable, decimal carriedOut, long version)
    {
        if (version <= SourceVersion) return false;
        (Frequency, Start, End, Revision, Status, Output, Input, Payable, CarriedOut, SourceVersion) = ((frequency ?? "").Trim().ToLowerInvariant(), start, end, revision, (status ?? "").Trim().ToLowerInvariant(), output, input, payable, carriedOut, version);
        return true;
    }
}

public sealed class TaxReturnRowByKeySpec : SingleResultSpecification<TaxReturnRow>
{
    public TaxReturnRowByKeySpec(string company, int year, int period) => Query.Where(r => r.CompanyCode == company && r.Year == year && r.Period == period);
}

public sealed class TaxReturnRowsOfCompanySpec : Specification<TaxReturnRow>
{
    public TaxReturnRowsOfCompanySpec(string company) => Query.Where(r => r.CompanyCode == company).AsNoTracking();
}
