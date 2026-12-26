using System.Text.Json;

namespace ModularBlazor.Module.ERP.Reporting.Core.ProjectAggregate;

/// <summary>One month of a project as Projects last told us: what it cost and what was billed (invoices less credit notes), in the project's currency.</summary>
public sealed record ProjectMonthFigure(int Year, int Month, decimal Cost, decimal Billed);

/// <summary>
/// One project as Projects last told us (<c>erp-projects.project-changed.v1</c>): its status and its cost and billed amount by month, for the projects tile. Totals only: never a person,
/// a rate, a timesheet line or an invoice line. A newer send replaces it; an older or repeated one is ignored. The months are kept as one JSON text.
/// </summary>
public sealed class ProjectRow : AggregateRoot<int>, ITenantOwned
{
    public const string Active = "active";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private ProjectRow() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string ProjectCode { get; private set; } = "";
    public string Status { get; private set; } = "";
    public string BillingType { get; private set; } = "";
    public string Currency { get; private set; } = "";
    public string MonthsJson { get; private set; } = "[]";

    /// <summary>When Projects worked the figures out (UTC ticks): the newest send wins.</summary>
    public long SourceVersion { get; private set; }

    public IReadOnlyList<ProjectMonthFigure> Months => JsonSerializer.Deserialize<List<ProjectMonthFigure>>(MonthsJson, Json) ?? [];

    public static ProjectRow Create(string companyCode, string projectCode, string status, string billingType, string currency, IEnumerable<ProjectMonthFigure>? months, long version)
    {
        var row = new ProjectRow { CompanyCode = Rules.Code(companyCode), ProjectCode = (projectCode ?? "").Trim().ToUpperInvariant(), SourceVersion = -1 };
        row.Apply(status, billingType, currency, months, version);
        return row;
    }

    public bool Apply(string status, string billingType, string currency, IEnumerable<ProjectMonthFigure>? months, long version)
    {
        if (version <= SourceVersion) return false;
        (Status, BillingType, Currency, SourceVersion) = ((status ?? "").Trim().ToLowerInvariant(), (billingType ?? "").Trim().ToLowerInvariant(), Rules.Code(currency), version);
        MonthsJson = JsonSerializer.Serialize(months?.Where(m => m.Month is >= 1 and <= 12).ToList() ?? [], Json);
        return true;
    }
}

public sealed class ProjectRowByCodeSpec : SingleResultSpecification<ProjectRow>
{
    public ProjectRowByCodeSpec(string company, string project) => Query.Where(r => r.CompanyCode == company && r.ProjectCode == project);
}

public sealed class ProjectRowsOfCompanySpec : Specification<ProjectRow>
{
    public ProjectRowsOfCompanySpec(string company) => Query.Where(r => r.CompanyCode == company).AsNoTracking();
}
