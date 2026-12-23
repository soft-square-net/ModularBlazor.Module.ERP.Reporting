using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.ExpenseAggregate;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Expenses;

/// <summary>One category's total in <c>erp-expenses.claim-posted.v1</c>. Never a line's own figures.</summary>
public sealed record CategoryTotal(string CategoryCode, decimal Amount);

/// <summary><c>erp-expenses.claim-posted.v1</c>: a claim Finance booked. <c>Version</c> is Expenses' send number; a later send of the same claim replaces an earlier one.</summary>
public sealed record ClaimPosted(string CompanyCode, int ClaimId, string? Number, DateOnly Date, string Currency, string EntryNumber, int Version, decimal Total, IReadOnlyList<CategoryTotal>? Categories);

/// <summary>
/// Keeps each booked claim's totals per category. A newer send changes the claim's rows in place (a category the send no longer has is set to zero); an older or repeated send changes nothing,
/// however late it arrives. The platform saves with the inbox row, so the handler never saves (a new row goes through the repository, as in the other copies).
/// </summary>
public sealed class ClaimPostedHandler(IRepository<ExpenseRow> rows) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<ClaimPosted>();
        var company = Rules.Code(e.CompanyCode);
        if (company.Length == 0 || e.ClaimId <= 0 || e.Categories is null) return;

        var held = (await rows.ListAsync(new ExpenseRowsOfClaimSpec(company, e.ClaimId), ct)).ToDictionary(r => r.CategoryCode);
        if (held.Values.Any(r => r.SourceVersion >= e.Version)) return; // an older or repeated send: every send writes all of the claim's rows with its own version
        var sent = new HashSet<string>();
        foreach (var c in e.Categories)
        {
            var key = Rules.Code(c.CategoryCode);
            if (key.Length == 0 || !sent.Add(key)) continue; // two entries for one category: the first counts
            if (held.TryGetValue(key, out var row)) row.Apply(e.Date, e.Currency, c.Amount, e.EntryNumber, e.Version);
            else await rows.AddAsync(ExpenseRow.Create(company, e.ClaimId, key, e.Date, e.Currency, c.Amount, e.EntryNumber, e.Version), ct);
        }
        foreach (var (key, row) in held.Where(h => !sent.Contains(h.Key))) row.Apply(e.Date, e.Currency, 0, e.EntryNumber, e.Version);
    }
}
