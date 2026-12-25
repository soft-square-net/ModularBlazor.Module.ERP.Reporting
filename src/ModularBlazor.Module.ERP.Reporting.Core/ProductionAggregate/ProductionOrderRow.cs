namespace ModularBlazor.Module.ERP.Reporting.Core.ProductionAggregate;

/// <summary>
/// One work order as Manufacturing last told us (<c>erp-manufacturing.order-changed.v1</c>): status, quantities and the cost so far (materials issued and operations worked),
/// for the production tile. Totals only: never a line, a lot or a person. A newer version replaces it; an older or repeated one is ignored.
/// </summary>
public sealed class ProductionOrderRow : AggregateRoot<int>, ITenantOwned
{
    public const string InProgress = "in-progress";
    public const string Released = "released";
    public const string Completed = "completed";

    private ProductionOrderRow() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string Number { get; private set; } = "";
    public string ItemCode { get; private set; } = "";
    public string Status { get; private set; } = "";
    public decimal Quantity { get; private set; }
    public decimal ReceivedQuantity { get; private set; }
    public decimal IssuedMaterials { get; private set; }
    public decimal ActualOperations { get; private set; }
    public string Currency { get; private set; } = "";
    public DateOnly? CompletedOn { get; private set; }
    public int SourceVersion { get; private set; }

    /// <summary>What the order cost so far: the materials issued and the operations worked.</summary>
    public decimal Cost => IssuedMaterials + ActualOperations;

    public static ProductionOrderRow Create(string companyCode, string number, string itemCode, string status, decimal quantity, decimal received, decimal materials, decimal operations,
        string currency, DateOnly? completedOn, int version)
    {
        var row = new ProductionOrderRow { CompanyCode = Rules.Code(companyCode), Number = (number ?? "").Trim(), SourceVersion = -1 };
        row.Apply(itemCode, status, quantity, received, materials, operations, currency, completedOn, version);
        return row;
    }

    public bool Apply(string itemCode, string status, decimal quantity, decimal received, decimal materials, decimal operations, string currency, DateOnly? completedOn, int version)
    {
        if (version <= SourceVersion) return false;
        (ItemCode, Status, Quantity, ReceivedQuantity, IssuedMaterials, ActualOperations, Currency, CompletedOn, SourceVersion) =
            (Rules.Code(itemCode), (status ?? "").Trim().ToLowerInvariant(), quantity, received, materials, operations, Rules.Code(currency), completedOn, version);
        return true;
    }
}

public sealed class ProductionOrderByNumberSpec : SingleResultSpecification<ProductionOrderRow>
{
    public ProductionOrderByNumberSpec(string company, string number) => Query.Where(r => r.CompanyCode == company && r.Number == number);
}

public sealed class ProductionOrdersOfCompanySpec : Specification<ProductionOrderRow>
{
    public ProductionOrdersOfCompanySpec(string company) => Query.Where(r => r.CompanyCode == company).AsNoTracking();
}
