using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.BudgetAggregate;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Budgets;

// This module's copies for the dashboard's budget tile. Only the members it uses. The platform saves with the inbox row, so a handler changes tracked rows and never saves
// (a new row goes through the repository, inside the same transaction).

/// <summary><c>erp-budgeting.status-changed.v1</c>: a budget after a move, with its plan per month, revenue and expense apart. <c>Version</c> is the budget's own.</summary>
public sealed record BudgetStatusChanged(
    string CompanyCode, int BudgetId, int Year, string Name, string Status, string Currency, int Version, IReadOnlyList<decimal>? RevenueMonths, IReadOnlyList<decimal>? ExpenseMonths);

/// <summary>Keeps the twelve months of a budget's plan and its status. A newer send changes the rows in place; an older or repeated one changes nothing, however late it arrives.</summary>
public sealed class BudgetStatusChangedHandler(IRepository<BudgetPlanRow> rows) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<BudgetStatusChanged>();
        var company = Rules.Code(e.CompanyCode);
        if (company.Length == 0 || e.BudgetId <= 0 || e.Year is < 2000 or > 2100) return;

        var held = (await rows.ListAsync(new BudgetPlanRowsOfBudgetSpec(company, e.BudgetId), ct)).ToDictionary(r => r.Month);
        if (held.Values.Any(r => r.SourceVersion >= e.Version)) return; // every send writes all twelve rows with its own version
        for (var month = 1; month <= 12; month++)
        {
            var revenue = e.RevenueMonths is { } r && r.Count >= month ? r[month - 1] : 0m;
            var expense = e.ExpenseMonths is { } x && x.Count >= month ? x[month - 1] : 0m;
            if (held.TryGetValue(month, out var row)) row.Apply(e.Name, e.Status, e.Currency, revenue, expense, e.Version);
            else await rows.AddAsync(BudgetPlanRow.Create(company, e.BudgetId, e.Year, month, e.Name, e.Status, e.Currency, revenue, expense, e.Version), ct);
        }
    }
}

public sealed record ActualLine(string Account, decimal Debit, decimal Credit);

/// <summary><c>erp-finance.journal-posted.v1</c> as the budget tile reads it: the date matters here (the cash forecast's own copy of the event does not use it).</summary>
public sealed record ActualEntryPosted(string CompanyCode, string Number, DateOnly Date, IReadOnlyList<ActualLine>? Lines = null);

/// <summary>Adds an entry's debit and credit to the totals of each account it touches in the month of its date, once per (company, entry number). The lines are not kept.</summary>
public sealed class ActualEntryPostedHandler(IRepository<ActualEntryMark> marks, IRepository<ActualMonth> months) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<ActualEntryPosted>();
        var company = Rules.Code(e.CompanyCode);
        var number = (e.Number ?? "").Trim();
        if (company.Length == 0 || number.Length == 0 || e.Date.Year < 2000) return;
        if (await marks.AnyAsync(new ActualEntryMarkSpec(company, number), ct)) return;

        // One total per account first: two lines of one account in one entry must not each look for a row that is not saved yet.
        var perAccount = (e.Lines ?? []).Where(l => !string.IsNullOrWhiteSpace(l.Account))
            .GroupBy(l => Rules.Code(l.Account)).Select(g => (Account: g.Key, Debit: g.Sum(l => l.Debit), Credit: g.Sum(l => l.Credit))).ToList();
        foreach (var (account, debit, credit) in perAccount)
        {
            if (await months.FirstOrDefaultAsync(new ActualMonthByKeySpec(company, account, e.Date.Year, e.Date.Month), ct) is { } held) held.Add(debit, credit);
            else await months.AddAsync(ActualMonth.Create(company, account, e.Date.Year, e.Date.Month, debit, credit), ct);
        }
        await marks.AddAsync(ActualEntryMark.Create(company, number), ct);
    }
}

/// <summary><c>erp-finance.account-changed.v1</c>: only the type and the removed flag are kept.</summary>
public sealed record AccountTypeChanged(string CompanyCode, string Code, string Type, bool Removed, int Version);

public sealed class AccountTypeChangedHandler(IRepository<AccountTypeCopy> copies) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<AccountTypeChanged>();
        var company = Rules.Code(e.CompanyCode);
        var code = Rules.Code(e.Code);
        if (company.Length == 0 || code.Length == 0) return;
        if (await copies.FirstOrDefaultAsync(new AccountTypeByCodeSpec(company, code), ct) is { } copy) copy.Apply(e.Type, e.Removed, e.Version);
        else await copies.AddAsync(AccountTypeCopy.Create(company, code, e.Type, e.Removed, e.Version), ct);
    }
}
