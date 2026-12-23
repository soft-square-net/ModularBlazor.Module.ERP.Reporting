namespace ModularBlazor.Module.ERP.Reporting.Core.SalesAggregate;

public static class SaleKinds
{
    public const string Invoice = "invoice";
    public const string CreditNote = "credit-note";
}

/// <summary>
/// One line of a posted sales document, as Reporting keeps it (from <c>erp-finance.sales-posted.v1</c>). One row per (company, kind, number, line), so the same
/// document arriving twice is recorded once. A credit note is stored <b>negative</b> (quantity and net), so sums need no sign logic. A line with no item has a
/// null <c>ItemCode</c>; a document with no lines at all is one row with no item and the document's net. The currency is kept: a document whose currency is not
/// the company's is counted, never summed.
/// </summary>
public sealed class SaleRow : AggregateRoot<int>, ITenantOwned
{
    private SaleRow() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string Kind { get; private set; } = "";
    public string Number { get; private set; } = "";
    public int Line { get; private set; }
    public DateOnly Date { get; private set; }
    public string PartyCode { get; private set; } = "";
    public string? PartyNameEn { get; private set; }
    public string? PartyNameAr { get; private set; }
    public string Currency { get; private set; } = "";
    public string? ItemCode { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal Net { get; private set; }

    public static SaleRow Create(
        string companyCode, string kind, string number, int line, DateOnly date, string partyCode, string? partyNameEn, string? partyNameAr, string currency,
        string? itemCode, decimal quantity, decimal net)
    {
        kind = (kind ?? "").Trim().ToLowerInvariant();
        if (kind is not (SaleKinds.Invoice or SaleKinds.CreditNote)) throw new DomainException($"A sales document is an invoice or a credit note, not '{kind}'.");
        var sign = kind == SaleKinds.CreditNote ? -1m : 1m;
        return new()
        {
            CompanyCode = Rules.Code(companyCode), Kind = kind, Number = (number ?? "").Trim(), Line = line, Date = date, PartyCode = Rules.Code(partyCode),
            PartyNameEn = Rules.Text(partyNameEn, Rules.NameMaxLength), PartyNameAr = Rules.Text(partyNameAr, Rules.NameMaxLength), Currency = Rules.Code(currency),
            ItemCode = Rules.Text(itemCode, Rules.CodeMaxLength) is { } item ? Rules.Code(item) : null, Quantity = sign * Math.Abs(quantity), Net = sign * Math.Abs(net)
        };
    }
}

/// <summary>
/// What an inventory delivery cost, one row per (company, stock document number, line) from <c>erp-inventory.order-delivery.v1</c>. The event has no date and no
/// customer, so those are looked up when a report is made (<see cref="StockDocumentCopy"/>, <see cref="OrderCustomerCopy"/>), whichever arrived first.
/// A reversal has negative quantities, so its cost is negative.
/// </summary>
public sealed class DeliveryCostRow : AggregateRoot<int>, ITenantOwned
{
    private DeliveryCostRow() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string DocumentNumber { get; private set; } = "";
    public int Line { get; private set; }
    public string OrderNumber { get; private set; } = "";
    public string ItemCode { get; private set; } = "";
    public decimal Quantity { get; private set; }
    public decimal UnitCost { get; private set; }
    public string? Reverses { get; private set; }

    public static DeliveryCostRow Create(string companyCode, string documentNumber, int line, string orderNumber, string itemCode, decimal quantity, decimal unitCost, string? reverses) =>
        new()
        {
            CompanyCode = Rules.Code(companyCode), DocumentNumber = (documentNumber ?? "").Trim(), Line = line, OrderNumber = (orderNumber ?? "").Trim(), ItemCode = Rules.Code(itemCode),
            Quantity = quantity, UnitCost = unitCost, Reverses = Rules.Text(reverses, Rules.NumberMaxLength)
        };

    /// <summary>Cost of goods sold of the row: quantity x unit cost, to two decimals (so rows add up exactly).</summary>
    public decimal Cost => decimal.Round(Quantity * UnitCost, 2, MidpointRounding.AwayFromZero);
}

/// <summary>Which customer a Sales order is for (from <c>erp-sales.order-changed.v1</c>), to give a delivery's cost its customer. Takes only a newer version.</summary>
public sealed class OrderCustomerCopy : AggregateRoot<int>, ITenantOwned
{
    private OrderCustomerCopy() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string OrderNumber { get; private set; } = "";
    public string CustomerCode { get; private set; } = "";
    public int SourceVersion { get; private set; }

    public static OrderCustomerCopy Create(string companyCode, string orderNumber, string customerCode, int version) =>
        new() { CompanyCode = Rules.Code(companyCode), OrderNumber = (orderNumber ?? "").Trim(), CustomerCode = Rules.Code(customerCode), SourceVersion = version };

    public void Apply(string customerCode, int version)
    {
        if (version <= SourceVersion) return;
        (CustomerCode, SourceVersion) = (Rules.Code(customerCode), version);
    }
}

/// <summary>
/// The date of a stock document (from <c>erp-inventory.stock-posted.v1</c>), to give a delivery's cost its day, and the document's value (R4: the sum of its moves' values,
/// signed, so a reversal takes back what it reverses and a transfer is worth nothing net). Not the moves themselves. <c>ValueKnown</c> is false for a document held before the
/// value was kept, or whose event carried no moves; a repeat of the event fills it once, and a known value is never changed.
/// </summary>
public sealed class StockDocumentCopy : AggregateRoot<int>, ITenantOwned
{
    private StockDocumentCopy() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string Number { get; private set; } = "";
    public string Kind { get; private set; } = "";
    public DateOnly Date { get; private set; }
    public decimal Value { get; private set; }
    public bool ValueKnown { get; private set; }

    public static StockDocumentCopy Create(string companyCode, string number, string kind, DateOnly date, decimal? value = null) =>
        new()
        {
            CompanyCode = Rules.Code(companyCode), Number = (number ?? "").Trim(), Kind = Rules.Text(kind, Rules.CodeMaxLength) ?? "", Date = date,
            Value = value ?? 0m, ValueKnown = value is not null
        };

    /// <returns>False when the value is already known (it is never changed).</returns>
    public bool TakeValue(decimal value)
    {
        if (ValueKnown) return false;
        (Value, ValueKnown) = (value, true);
        return true;
    }
}

/// <summary>An item's names (from <c>erp-masterdata.item-changed.v1</c>), to show them beside the code. Takes only a newer version.</summary>
public sealed class ItemCopy : AggregateRoot<int>, ITenantOwned
{
    private ItemCopy() { } // EF Core

    public string TenantId { get; set; } = "";
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public int SourceVersion { get; private set; }

    public static ItemCopy Create(string code, string nameEn, string nameAr, int version) =>
        new() { Code = Rules.Code(code), NameEn = Rules.Text(nameEn, Rules.NameMaxLength) ?? "", NameAr = Rules.Text(nameAr, Rules.NameMaxLength) ?? "", SourceVersion = version };

    public void Apply(string nameEn, string nameAr, int version)
    {
        if (version <= SourceVersion) return;
        (NameEn, NameAr, SourceVersion) = (Rules.Text(nameEn, Rules.NameMaxLength) ?? "", Rules.Text(nameAr, Rules.NameMaxLength) ?? "", version);
    }
}

public sealed class SaleRowsOfDocumentSpec : Specification<SaleRow>
{
    public SaleRowsOfDocumentSpec(string company, string kind, string number) => Query.Where(r => r.CompanyCode == company && r.Kind == kind && r.Number == number);
}

public sealed class SaleRowsOfCompanySpec : Specification<SaleRow>
{
    public SaleRowsOfCompanySpec(string company) => Query.Where(r => r.CompanyCode == company);
}

public sealed class SaleRowsInPeriodSpec : Specification<SaleRow>
{
    public SaleRowsInPeriodSpec(string company, DateOnly from, DateOnly to) => Query.Where(r => r.CompanyCode == company && r.Date >= from && r.Date <= to);
}

public sealed class DeliveryCostRowsOfDocumentSpec : Specification<DeliveryCostRow>
{
    public DeliveryCostRowsOfDocumentSpec(string company, string documentNumber) => Query.Where(r => r.CompanyCode == company && r.DocumentNumber == documentNumber);
}

public sealed class DeliveryCostRowsOfCompanySpec : Specification<DeliveryCostRow>
{
    public DeliveryCostRowsOfCompanySpec(string company) => Query.Where(r => r.CompanyCode == company);
}

public sealed class OrderCustomerByNumberSpec : SingleResultSpecification<OrderCustomerCopy>
{
    public OrderCustomerByNumberSpec(string company, string orderNumber) => Query.Where(o => o.CompanyCode == company && o.OrderNumber == orderNumber);
}

public sealed class OrderCustomersOfCompanySpec : Specification<OrderCustomerCopy>
{
    public OrderCustomersOfCompanySpec(string company) => Query.Where(o => o.CompanyCode == company);
}

public sealed class StockDocumentByNumberSpec : SingleResultSpecification<StockDocumentCopy>
{
    public StockDocumentByNumberSpec(string company, string number) => Query.Where(d => d.CompanyCode == company && d.Number == number);
}

public sealed class StockDocumentsOfCompanySpec : Specification<StockDocumentCopy>
{
    public StockDocumentsOfCompanySpec(string company) => Query.Where(d => d.CompanyCode == company);
}

/// <summary>Only what the stock value needs: the value and whether it is known, of each document of the company.</summary>
public sealed class StockDocumentValuesOfCompanySpec : Specification<StockDocumentCopy>
{
    public StockDocumentValuesOfCompanySpec(string company) => Query.Where(d => d.CompanyCode == company).AsNoTracking();
}

public sealed class ItemCopyByCodeSpec : SingleResultSpecification<ItemCopy>
{
    public ItemCopyByCodeSpec(string code) => Query.Where(i => i.Code == code);
}
