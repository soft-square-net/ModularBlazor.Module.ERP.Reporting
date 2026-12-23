using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.DepreciationAggregate;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Depreciation;

/// <summary>One asset class's total in <c>erp-fixedassets.depreciation-posted.v1</c>. Never an asset's own figures.</summary>
public sealed record ClassDepreciation(string ClassCode, int Assets, decimal Amount);

/// <summary><c>erp-fixedassets.depreciation-posted.v1</c>: a run Finance booked. <c>Version</c> is FixedAssets' send number; a later send of the same month replaces an earlier one.</summary>
public sealed record DepreciationPosted(string CompanyCode, int Year, int Month, string Currency, string EntryNumber, int Version, decimal Total, IReadOnlyList<ClassDepreciation>? Classes);

/// <summary>
/// Keeps the month's depreciation per asset class. A newer send changes the rows in place (a class the send no longer has is set to zero); an older or repeated send changes
/// nothing, however late it arrives. The platform saves with the inbox row, so the handler never saves (a new row goes through the repository, as in the other copies).
/// </summary>
public sealed class DepreciationPostedHandler(IRepository<DepreciationRow> rows) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<DepreciationPosted>();
        var company = Rules.Code(e.CompanyCode);
        if (company.Length == 0 || e.Year is < 2000 or > 2100 || e.Month is < 1 or > 12 || e.Classes is null) return;

        var held = (await rows.ListAsync(new DepreciationRowsOfMonthSpec(company, e.Year, e.Month), ct)).ToDictionary(r => r.ClassCode);
        if (held.Values.Any(r => r.SourceVersion >= e.Version)) return; // an older or repeated send: every send writes all the month's rows with its own version
        var sent = new HashSet<string>();
        foreach (var c in e.Classes)
        {
            var key = Rules.Code(c.ClassCode);
            if (key.Length == 0 || !sent.Add(key)) continue; // two entries for one class: the first counts
            if (held.TryGetValue(key, out var row)) row.Apply(e.Currency, c.Assets, c.Amount, e.EntryNumber, e.Version);
            else await rows.AddAsync(DepreciationRow.Create(company, e.Year, e.Month, key, e.Currency, c.Assets, c.Amount, e.EntryNumber, e.Version), ct);
        }
        foreach (var (key, row) in held.Where(h => !sent.Contains(h.Key))) row.Apply(e.Currency, 0, 0, e.EntryNumber, e.Version);
    }
}
