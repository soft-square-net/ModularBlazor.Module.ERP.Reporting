using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.ProductionAggregate;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Production;

/// <summary>Manufacturing's <c>erp-manufacturing.order-changed.v1</c> as this module reads it: only the members the tile uses.</summary>
public sealed record OrderChanged(
    string CompanyCode, int OrderId, string Number, string ItemCode, decimal Quantity, string Status, decimal ReceivedQuantity, decimal IssuedMaterials, decimal ActualOperations,
    string Currency, DateOnly PlannedStart, DateOnly? CompletedOn, int Version);

/// <summary>Keeps one row per order; a newer version replaces it. The platform saves with the inbox row, so this changes tracked rows and never saves.</summary>
public sealed class OrderChangedHandler(IRepository<ProductionOrderRow> rows) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<OrderChanged>();
        var company = Rules.Code(e.CompanyCode);
        var number = (e.Number ?? "").Trim();
        if (company.Length == 0 || number.Length == 0) return;
        if (await rows.FirstOrDefaultAsync(new ProductionOrderByNumberSpec(company, number), ct) is { } held)
            held.Apply(e.ItemCode, e.Status, e.Quantity, e.ReceivedQuantity, e.IssuedMaterials, e.ActualOperations, e.Currency, e.CompletedOn, e.Version);
        else await rows.AddAsync(ProductionOrderRow.Create(company, number, e.ItemCode, e.Status, e.Quantity, e.ReceivedQuantity, e.IssuedMaterials, e.ActualOperations, e.Currency, e.CompletedOn, e.Version), ct);
    }
}
