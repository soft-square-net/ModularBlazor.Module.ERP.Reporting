using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.BankReconciliationAggregate;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.BankTile;

/// <summary>Finance's <c>erp-finance.bank-reconciled.v1</c> as this module reads it: only the members the tile uses (never who signed, nor a reason).</summary>
public sealed record BankReconciled(string CompanyCode, string BankAccountCode, int StatementId, DateOnly FromDate, DateOnly ToDate, decimal ClosingBalance, decimal Difference, bool Signed, int Version);

/// <summary>Keeps one row per (company, statement); a newer send replaces it. The platform saves with the inbox row, so this changes tracked rows and never saves.</summary>
public sealed class BankReconciledHandler(IRepository<BankReconciliationRow> rows) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<BankReconciled>();
        var company = Rules.Code(e.CompanyCode);
        if (company.Length == 0 || e.StatementId < 1 || string.IsNullOrWhiteSpace(e.BankAccountCode)) return;
        if (await rows.FirstOrDefaultAsync(new BankReconciliationRowByKeySpec(company, e.StatementId), ct) is { } held) held.Apply(e.BankAccountCode, e.FromDate, e.ToDate, e.ClosingBalance, e.Difference, e.Signed, e.Version);
        else await rows.AddAsync(BankReconciliationRow.Create(company, e.StatementId, e.BankAccountCode, e.FromDate, e.ToDate, e.ClosingBalance, e.Difference, e.Signed, e.Version), ct);
    }
}
