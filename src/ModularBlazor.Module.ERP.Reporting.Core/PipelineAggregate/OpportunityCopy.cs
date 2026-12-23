namespace ModularBlazor.Module.ERP.Reporting.Core.PipelineAggregate;

/// <summary>
/// An opportunity as the pipeline tile needs it (from <c>erp-crm.opportunity-changed.v1</c>): its stage kind ("open", "won" or "lost"), its amount and weighted amount
/// and the currency. No title, customer or owner is kept. One row per (company, key); it takes only a newer version.
/// </summary>
public sealed class OpportunityCopy : AggregateRoot<int>, ITenantOwned
{
    private OpportunityCopy() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public Guid Key { get; private set; }
    public string StageKind { get; private set; } = "";
    public decimal Amount { get; private set; }
    public decimal Weighted { get; private set; }
    public string Currency { get; private set; } = "";
    public int SourceVersion { get; private set; }

    public bool IsOpen => StageKind == Stages.Open;

    public static OpportunityCopy Create(string companyCode, Guid key, string stageKind, decimal amount, decimal weighted, string currency, int version)
    {
        var copy = new OpportunityCopy { CompanyCode = Rules.Code(companyCode), Key = key, SourceVersion = int.MinValue };
        copy.Apply(stageKind, amount, weighted, currency, version);
        return copy;
    }

    /// <returns>False when the version is not newer than the copy's.</returns>
    public bool Apply(string stageKind, decimal amount, decimal weighted, string currency, int version)
    {
        if (version <= SourceVersion) return false;
        (StageKind, Amount, Weighted, Currency, SourceVersion) = (Stages.Of(stageKind), amount, weighted, Rules.Code(currency), version);
        return true;
    }
}

/// <summary>The stage kinds CRM publishes. Anything else is treated as closed, so a new kind never inflates the open pipeline.</summary>
public static class Stages
{
    public const string Open = "open";
    public const string Won = "won";
    public const string Lost = "lost";

    public static string Of(string? word) => (word ?? "").Trim().ToLowerInvariant() switch { Open => Open, Won => Won, Lost => Lost, _ => Lost };
}

public sealed class OpportunityByKeySpec : SingleResultSpecification<OpportunityCopy>
{
    public OpportunityByKeySpec(string company, Guid key) => Query.Where(o => o.CompanyCode == company && o.Key == key);
}

public sealed class OpportunitiesOfCompanySpec : Specification<OpportunityCopy>
{
    public OpportunitiesOfCompanySpec(string company) => Query.Where(o => o.CompanyCode == company).AsNoTracking();
}
