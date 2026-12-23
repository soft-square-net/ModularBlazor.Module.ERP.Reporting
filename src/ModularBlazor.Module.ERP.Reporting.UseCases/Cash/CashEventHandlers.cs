using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.CashAggregate;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Cash;

// This module's copies of what the cash flow forecast reads. Only the members it uses; the events carry more. The platform saves with the inbox row, so a handler
// changes tracked rows and never saves (a new row goes through the repository, inside the same transaction).

/// <summary><c>erp-finance.bank-account-changed.v1</c>. Bank accounts cannot be deleted, so there is no removed flag.</summary>
public sealed record BankAccountChanged(string CompanyCode, string Code, string NameEn, string NameAr, string LedgerAccount, bool IsActive, int Version);

public sealed record JournalPostedLine(string Account, decimal Debit, decimal Credit);

/// <summary><c>erp-finance.journal-posted.v1</c>: a posted entry, a reversal too (its own number, the sides swapped).</summary>
public sealed record JournalPosted(string CompanyCode, string Number, IReadOnlyList<JournalPostedLine>? Lines = null);

/// <summary><c>erp-finance.sales-posted.v1</c>, as the forecast reads it (the sales report's own copy is <c>SalesPosted</c>).</summary>
public sealed record SalesDuePosted(
    string CompanyCode, string Kind, string Number, DateOnly DueDate, string PartyCode, string Currency, decimal Gross, string? OriginalNumber = null,
    string? PartyNameEn = null, string? PartyNameAr = null);

/// <summary><c>erp-finance.purchase-posted.v1</c>: a bill or a debit note. The supplier's names are not in the event.</summary>
public sealed record PurchaseDuePosted(string CompanyCode, string Kind, string Number, DateOnly DueDate, string PartyCode, string Currency, decimal Gross, string? OriginalNumber = null);

public sealed record TreasuryAllocation(string DocumentNumber, decimal Amount);

/// <summary><c>erp-finance.treasury-posted.v1</c>: kind "receipt" or "payment" and what it settled.</summary>
public sealed record TreasuryDonePosted(string CompanyCode, string Kind, string Number, IReadOnlyList<TreasuryAllocation>? Allocations = null);

public sealed record PayrollDocumentRef(string SourceModule, string DocumentType, string DocumentId, int Version);

public sealed record PayrollPostingLine(string Role, decimal Amount);

/// <summary><c>erp-payroll.posting-requested.v1</c>: the amounts of a payroll run by role, never accounts and never a person's pay.</summary>
public sealed record PayrollPostingRequested(PayrollDocumentRef Document, string CompanyCode, DateOnly Date, string Currency, IReadOnlyList<PayrollPostingLine>? Lines = null);

/// <summary>Keeps a bank account's names, ledger account and active flag; only a newer version changes them.</summary>
public sealed class BankAccountChangedHandler(IRepository<BankAccountCopy> banks) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<BankAccountChanged>();
        var company = Rules.Code(e.CompanyCode);
        var code = Rules.Code(e.Code);
        if (company.Length == 0 || code.Length == 0 || string.IsNullOrWhiteSpace(e.LedgerAccount)) return;
        if (await banks.FirstOrDefaultAsync(new BankAccountCopyByCodeSpec(company, code), ct) is { } copy)
        {
            copy.Apply(e.NameEn, e.NameAr, e.LedgerAccount, e.IsActive, e.Version);
            return;
        }
        await banks.AddAsync(BankAccountCopy.Create(company, code, e.NameEn, e.NameAr, e.LedgerAccount, e.IsActive, e.Version), ct);
    }
}

/// <summary>Adds an entry's debit and credit to the running totals of each ledger account it touches, once per (company, entry number). The lines are not kept.</summary>
public sealed class JournalPostedHandler(IRepository<JournalEntryMark> marks, IRepository<LedgerBalance> balances) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<JournalPosted>();
        var company = Rules.Code(e.CompanyCode);
        var number = (e.Number ?? "").Trim();
        if (company.Length == 0 || number.Length == 0) return;
        if (await marks.AnyAsync(new JournalEntryMarkSpec(company, number), ct)) return;

        // One total per account first: two lines of one account in one entry must not each look for a row that is not saved yet.
        var perAccount = (e.Lines ?? []).Where(l => !string.IsNullOrWhiteSpace(l.Account))
            .GroupBy(l => Rules.Code(l.Account)).Select(g => (Account: g.Key, Debit: g.Sum(l => l.Debit), Credit: g.Sum(l => l.Credit))).ToList();
        foreach (var (account, debit, credit) in perAccount)
        {
            if (await balances.FirstOrDefaultAsync(new LedgerBalanceByAccountSpec(company, account), ct) is { } balance) balance.Add(debit, credit);
            else await balances.AddAsync(LedgerBalance.Create(company, account, debit, credit), ct);
        }
        await marks.AddAsync(JournalEntryMark.Create(company, number), ct);
    }
}

/// <summary>Keeps the due date and gross of a posted invoice or credit note, once.</summary>
public sealed class SalesDueHandler(IRepository<OpenItemRow> items) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<SalesDuePosted>();
        var kind = (e.Kind ?? "").Trim().ToLowerInvariant();
        if (OpenSides.OfKind(kind) != OpenSides.Sales) return;
        var company = Rules.Code(e.CompanyCode);
        var number = (e.Number ?? "").Trim();
        if (number.Length == 0 || await items.AnyAsync(new OpenItemByKeySpec(company, kind, number), ct)) return;
        await items.AddAsync(OpenItemRow.Create(company, kind, number, e.PartyCode, e.PartyNameEn, e.PartyNameAr, e.DueDate, e.Gross, e.Currency, e.OriginalNumber), ct);
    }
}

/// <summary>Keeps the due date and gross of a posted bill or debit note, once.</summary>
public sealed class PurchaseDueHandler(IRepository<OpenItemRow> items) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<PurchaseDuePosted>();
        var kind = (e.Kind ?? "").Trim().ToLowerInvariant();
        if (OpenSides.OfKind(kind) != OpenSides.Purchase) return;
        var company = Rules.Code(e.CompanyCode);
        var number = (e.Number ?? "").Trim();
        if (number.Length == 0 || await items.AnyAsync(new OpenItemByKeySpec(company, kind, number), ct)) return;
        await items.AddAsync(OpenItemRow.Create(company, kind, number, e.PartyCode, null, null, e.DueDate, e.Gross, e.Currency, e.OriginalNumber), ct);
    }
}

/// <summary>Keeps what a receipt or payment settled, once per treasury number. An advance (what no document took) is not in the allocations and is ignored.</summary>
public sealed class TreasuryPostedHandler(IRepository<SettlementRow> settlements) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<TreasuryDonePosted>();
        var side = (e.Kind ?? "").Trim().ToLowerInvariant() switch { "receipt" => OpenSides.Sales, "payment" => OpenSides.Purchase, _ => null };
        var company = Rules.Code(e.CompanyCode);
        var number = (e.Number ?? "").Trim();
        if (side is null || number.Length == 0 || e.Allocations is not { Count: > 0 } allocations) return;
        if (await settlements.AnyAsync(new SettlementsOfTreasurySpec(company, side, number), ct)) return;
        // A document named twice in one receipt is one settlement of the total.
        var rows = allocations.Where(a => !string.IsNullOrWhiteSpace(a.DocumentNumber) && a.Amount != 0m)
            .GroupBy(a => a.DocumentNumber.Trim()).Select(g => SettlementRow.Create(company, number, side, g.Key, g.Sum(a => a.Amount))).ToList();
        if (rows.Count > 0) await settlements.AddRangeAsync(rows, ct);
    }
}

/// <summary>
/// Keeps the net pay due of a payroll run and its date, the latest attempt per run. Other document types and other modules' posting requests are ignored
/// (this module is subscribed to Payroll's event only, and the document type is checked as well).
/// </summary>
public sealed class PayrollPostingHandler(IRepository<PayrollRunCopy> runs) : IIntegrationEventHandler
{
    public const string SourceModule = "erp-payroll";
    public const string DocumentType = "payroll-run";
    public const string NetPayRole = "net-pay-due";

    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<PayrollPostingRequested>();
        if (e.Document is not { } document || document.SourceModule != SourceModule || document.DocumentType != DocumentType || string.IsNullOrWhiteSpace(document.DocumentId)) return;
        var company = Rules.Code(e.CompanyCode);
        var id = document.DocumentId.Trim();
        var net = (e.Lines ?? []).Where(l => l.Role == NetPayRole).Sum(l => l.Amount);
        if (await runs.FirstOrDefaultAsync(new PayrollRunByIdSpec(company, id), ct) is { } copy)
        {
            copy.Apply(e.Date, net, e.Currency, document.Version);
            return;
        }
        await runs.AddAsync(PayrollRunCopy.Create(company, id, e.Date, net, e.Currency, document.Version), ct);
    }
}
