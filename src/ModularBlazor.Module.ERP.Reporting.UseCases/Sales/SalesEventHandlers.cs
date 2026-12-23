using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.SalesAggregate;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Sales;

// This module's copies of what it reads. Only the members it uses; the events carry more. The platform saves with the inbox row, so a handler changes
// tracked rows and never saves (adding a new row goes through the repository, as in the other modules' copies).

/// <summary>A line of <c>erp-finance.sales-posted.v1</c>. <c>ItemCode</c> is null for a line that names none.</summary>
public sealed record SalesPostedLine(int LineNumber, string? ItemCode, decimal Quantity, decimal Net);

/// <summary>A posted invoice or credit note ("invoice" or "credit-note"). <c>Lines</c> may be missing in older events.</summary>
public sealed record SalesPosted(
    string CompanyCode, string Kind, string Number, DateOnly Date, string PartyCode, string Currency, decimal Net, decimal Tax, decimal Gross,
    IReadOnlyList<SalesPostedLine>? Lines = null, string? PartyNameEn = null, string? PartyNameAr = null);

public sealed record OrderDeliveryLine(int OrderLine, string ItemCode, decimal Quantity, decimal UnitCost);

/// <summary><c>erp-inventory.order-delivery.v1</c>: goods delivered against a Sales order, or (negative quantities, with <c>Reverses</c>) a delivery reversed.</summary>
public sealed record OrderDeliveryPosted(string CompanyCode, string OrderNumber, string DocumentNumber, string? Reverses, IReadOnlyList<OrderDeliveryLine> Lines);

/// <summary>A move of <c>erp-inventory.stock-posted.v1</c>: only its signed value (negative when stock goes out) is read.</summary>
public sealed record StockMovedValue(decimal Value);

/// <summary>
/// <c>erp-inventory.stock-posted.v1</c>: the document's number, kind and date are kept, and the sum of its moves' values (R4). <c>Moves</c> is null in an event that carries none
/// (the value then stays unknown).
/// </summary>
public sealed record StockPosted(string CompanyCode, string Kind, string Number, DateOnly Date, IReadOnlyList<StockMovedValue>? Moves = null);

/// <summary><c>erp-sales.order-changed.v1</c>: only the order's customer is kept.</summary>
public sealed record OrderChanged(string CompanyCode, string Number, string CustomerCode, int Version);

/// <summary><c>erp-masterdata.item-changed.v1</c>: the names.</summary>
public sealed record ItemChanged(string Code, string NameEn, string NameAr, int Version);

/// <summary>Records a posted invoice or credit note once: a document that is already held is ignored. A credit note counts negative.</summary>
public sealed class SalesPostedHandler(IRepository<SaleRow> rows) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<SalesPosted>();
        var company = Rules.Code(e.CompanyCode);
        var kind = (e.Kind ?? "").Trim().ToLowerInvariant();
        if (kind is not (SaleKinds.Invoice or SaleKinds.CreditNote)) return;
        var number = (e.Number ?? "").Trim();
        if (await rows.AnyAsync(new SaleRowsOfDocumentSpec(company, kind, number), ct)) return;

        var lines = e.Lines is { Count: > 0 } given
            ? given.Select((l, i) => SaleRow.Create(company, kind, number, i + 1, e.Date, e.PartyCode, e.PartyNameEn, e.PartyNameAr, e.Currency, l.ItemCode, l.Quantity, l.Net)).ToList()
            // No lines: the whole net, under "no item".
            : [SaleRow.Create(company, kind, number, 1, e.Date, e.PartyCode, e.PartyNameEn, e.PartyNameAr, e.Currency, null, 0m, e.Net)];
        await rows.AddRangeAsync(lines, ct);
    }
}

/// <summary>Keeps what a delivery cost, once per stock document. A reversal arrives as its own document with negative quantities.</summary>
public sealed class OrderDeliveryHandler(IRepository<DeliveryCostRow> rows) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<OrderDeliveryPosted>();
        var company = Rules.Code(e.CompanyCode);
        var document = (e.DocumentNumber ?? "").Trim();
        if (document.Length == 0 || e.Lines is not { Count: > 0 } lines) return;
        if (await rows.AnyAsync(new DeliveryCostRowsOfDocumentSpec(company, document), ct)) return;
        await rows.AddRangeAsync(lines.Select((l, i) => DeliveryCostRow.Create(company, document, i + 1, e.OrderNumber, l.ItemCode, l.Quantity, l.UnitCost, e.Reverses)).ToList(), ct);
    }
}

/// <summary>
/// Keeps the date of each stock document, once, and its value: the sum of the moves' values. A document held without a value (from before the value was kept) is filled by a repeat
/// of its event; a known value is never changed.
/// </summary>
public sealed class StockPostedHandler(IRepository<StockDocumentCopy> documents) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<StockPosted>();
        var company = Rules.Code(e.CompanyCode);
        var number = (e.Number ?? "").Trim();
        if (number.Length == 0) return;
        decimal? value = e.Moves is null ? null : e.Moves.Sum(m => m.Value);
        if (await documents.FirstOrDefaultAsync(new StockDocumentByNumberSpec(company, number), ct) is { } held)
        {
            if (value is { } filled) held.TakeValue(filled);
            return;
        }
        await documents.AddAsync(StockDocumentCopy.Create(company, number, e.Kind, e.Date, value), ct);
    }
}

/// <summary>Keeps which customer an order is for; only a newer version changes it.</summary>
public sealed class OrderChangedHandler(IRepository<OrderCustomerCopy> orders) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<OrderChanged>();
        var company = Rules.Code(e.CompanyCode);
        var number = (e.Number ?? "").Trim();
        if (number.Length == 0 || string.IsNullOrWhiteSpace(e.CustomerCode)) return;
        if (await orders.FirstOrDefaultAsync(new OrderCustomerByNumberSpec(company, number), ct) is { } copy)
        {
            copy.Apply(e.CustomerCode, e.Version);
            return;
        }
        await orders.AddAsync(OrderCustomerCopy.Create(company, number, e.CustomerCode, e.Version), ct);
    }
}

/// <summary>Keeps an item's names; only a newer version changes them.</summary>
public sealed class ItemChangedHandler(IRepository<ItemCopy> items) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<ItemChanged>();
        var code = Rules.Code(e.Code);
        if (code.Length == 0) return;
        if (await items.FirstOrDefaultAsync(new ItemCopyByCodeSpec(code), ct) is { } copy)
        {
            copy.Apply(e.NameEn, e.NameAr, e.Version);
            return;
        }
        await items.AddAsync(ItemCopy.Create(code, e.NameEn, e.NameAr, e.Version), ct);
    }
}
