using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.GroupRunAggregate;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.GroupTile;

/// <summary>Consolidation's <c>erp-consolidation.run-changed.v1</c> as this module reads it: only the members the tile uses. <c>Version</c> is the UTC ticks of the change.</summary>
public sealed record RunChanged(string GroupCode, string ParentCompany, string Currency, int Year, int Month, string Status, decimal Revenue, decimal Expenses, decimal Profit, long Version);

/// <summary>Keeps one row per (parent company, group, month); a newer send replaces it. The platform saves with the inbox row, so this changes tracked rows and never saves.</summary>
public sealed class RunChangedHandler(IRepository<GroupRunRow> rows) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<RunChanged>();
        var company = Rules.Code(e.ParentCompany);
        var group = (e.GroupCode ?? "").Trim().ToUpperInvariant();
        if (company.Length == 0 || group.Length == 0 || e.Year < 2000 || e.Month is < 1 or > 12) return;
        if (await rows.FirstOrDefaultAsync(new GroupRunRowByKeySpec(company, group, e.Year, e.Month), ct) is { } held) held.Apply(e.Status, e.Currency, e.Revenue, e.Expenses, e.Profit, e.Version);
        else await rows.AddAsync(GroupRunRow.Create(company, group, e.Year, e.Month, e.Status, e.Currency, e.Revenue, e.Expenses, e.Profit, e.Version), ct);
    }
}
