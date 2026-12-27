namespace ModularBlazor.Module.ERP.Reporting.Core.GroupRunAggregate;

/// <summary>
/// One consolidation run as Consolidation last told us (<c>erp-consolidation.run-changed.v1</c>), for the Group tile of the group's parent company: its status and the group's year-to-date revenue,
/// expenses and profit after eliminations, in the group's currency. Totals only: never a member, an account or a rate. A newer send replaces it; an older or repeated one is ignored.
/// </summary>
public sealed class GroupRunRow : AggregateRoot<int>, ITenantOwned
{
    public const string Final = "final";

    private GroupRunRow() { } // EF Core

    public string TenantId { get; set; } = "";

    /// <summary>The group's parent company: the dashboard that shows the tile.</summary>
    public string CompanyCode { get; private set; } = "";

    public string GroupCode { get; private set; } = "";
    public int Year { get; private set; }
    public int Month { get; private set; }
    public string Status { get; private set; } = "";
    public string Currency { get; private set; } = "";
    public decimal Revenue { get; private set; }
    public decimal Expenses { get; private set; }
    public decimal Profit { get; private set; }

    /// <summary>When Consolidation made the change (UTC ticks): the newest send wins.</summary>
    public long SourceVersion { get; private set; }

    public static GroupRunRow Create(string companyCode, string groupCode, int year, int month, string status, string currency, decimal revenue, decimal expenses, decimal profit, long version)
    {
        var row = new GroupRunRow { CompanyCode = Rules.Code(companyCode), GroupCode = (groupCode ?? "").Trim().ToUpperInvariant(), Year = year, Month = month, SourceVersion = -1 };
        row.Apply(status, currency, revenue, expenses, profit, version);
        return row;
    }

    public bool Apply(string status, string currency, decimal revenue, decimal expenses, decimal profit, long version)
    {
        if (version <= SourceVersion) return false;
        (Status, Currency, Revenue, Expenses, Profit, SourceVersion) = ((status ?? "").Trim().ToLowerInvariant(), Rules.Code(currency), revenue, expenses, profit, version);
        return true;
    }
}

public sealed class GroupRunRowByKeySpec : SingleResultSpecification<GroupRunRow>
{
    public GroupRunRowByKeySpec(string company, string group, int year, int month) => Query.Where(r => r.CompanyCode == company && r.GroupCode == group && r.Year == year && r.Month == month);
}

public sealed class GroupRunRowsOfCompanySpec : Specification<GroupRunRow>
{
    public GroupRunRowsOfCompanySpec(string company) => Query.Where(r => r.CompanyCode == company).AsNoTracking();
}
