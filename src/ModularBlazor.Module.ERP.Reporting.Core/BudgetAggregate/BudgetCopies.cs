namespace ModularBlazor.Module.ERP.Reporting.Core.BudgetAggregate;

/// <summary>
/// One month of a budget's plan, from <c>erp-budgeting.status-changed.v1</c>: revenue and expense apart, never an account. Twelve rows per (company, budget). A newer send (the budget's
/// version) replaces the status and the amounts in place; an older or repeated one changes nothing. Only an approved budget counts for the dashboard.
/// </summary>
public sealed class BudgetPlanRow : AggregateRoot<int>, ITenantOwned
{
    public const string Approved = "approved";

    private BudgetPlanRow() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public int BudgetId { get; private set; }
    public int Year { get; private set; }

    /// <summary>1 (January) to 12.</summary>
    public int Month { get; private set; }

    public string Name { get; private set; } = "";
    public string Status { get; private set; } = "";
    public string Currency { get; private set; } = "";
    public decimal Revenue { get; private set; }
    public decimal Expense { get; private set; }
    public int SourceVersion { get; private set; }

    public bool IsApproved => string.Equals(Status, Approved, StringComparison.OrdinalIgnoreCase);

    public static BudgetPlanRow Create(string companyCode, int budgetId, int year, int month, string name, string status, string currency, decimal revenue, decimal expense, int version)
    {
        var row = new BudgetPlanRow { CompanyCode = Rules.Code(companyCode), BudgetId = budgetId, Year = year, Month = month, SourceVersion = -1 };
        row.Apply(name, status, currency, revenue, expense, version);
        return row;
    }

    /// <returns>False when the version is not newer than the row's.</returns>
    public bool Apply(string name, string status, string currency, decimal revenue, decimal expense, int version)
    {
        if (version <= SourceVersion) return false;
        (Name, Status, Currency, Revenue, Expense, SourceVersion) = (Rules.Text(name, Rules.NameMaxLength) ?? "", (status ?? "").Trim().ToLowerInvariant(), Rules.Code(currency), revenue, expense, version);
        return true;
    }
}

public sealed class BudgetPlanRowsOfBudgetSpec : Specification<BudgetPlanRow>
{
    public BudgetPlanRowsOfBudgetSpec(string company, int budgetId) => Query.Where(r => r.CompanyCode == company && r.BudgetId == budgetId);
}

public sealed class BudgetPlanRowsOfCompanySpec : Specification<BudgetPlanRow>
{
    public BudgetPlanRowsOfCompanySpec(string company) => Query.Where(r => r.CompanyCode == company).AsNoTracking();
}

/// <summary>
/// What Finance posted to one account in one month, the running debit and credit totals from <c>erp-finance.journal-posted.v1</c> (the lines are not kept). The month is the month of the entry's date.
/// Kept apart from the cash forecast's <c>LedgerBalance</c>, which has no month. Whether the account is an expense is read from <see cref="AccountTypeCopy"/> when the figure is used.
/// </summary>
public sealed class ActualMonth : AggregateRoot<int>, ITenantOwned
{
    private ActualMonth() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string Account { get; private set; } = "";
    public int Year { get; private set; }
    public int Month { get; private set; }
    public decimal Debit { get; private set; }
    public decimal Credit { get; private set; }

    public static ActualMonth Create(string companyCode, string account, int year, int month, decimal debit, decimal credit) =>
        new() { CompanyCode = Rules.Code(companyCode), Account = Rules.Code(account), Year = year, Month = month, Debit = debit, Credit = credit };

    public void Add(decimal debit, decimal credit) => (Debit, Credit) = (Debit + debit, Credit + credit);
}

/// <summary>A journal entry already added to <see cref="ActualMonth"/>, so the same entry arriving twice (a replay) counts once.</summary>
public sealed class ActualEntryMark : AggregateRoot<int>, ITenantOwned
{
    private ActualEntryMark() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string Number { get; private set; } = "";

    public static ActualEntryMark Create(string companyCode, string number) => new() { CompanyCode = Rules.Code(companyCode), Number = (number ?? "").Trim() };
}

/// <summary>The type of a ledger account (Revenue, Expense, ...) from <c>erp-finance.account-changed.v1</c>; a newer version replaces it.</summary>
public sealed class AccountTypeCopy : AggregateRoot<int>, ITenantOwned
{
    private AccountTypeCopy() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string Code { get; private set; } = "";
    public string Type { get; private set; } = "";
    public bool Removed { get; private set; }
    public int SourceVersion { get; private set; }

    public bool IsExpense => !Removed && string.Equals(Type, "Expense", StringComparison.OrdinalIgnoreCase);

    public static AccountTypeCopy Create(string companyCode, string code, string type, bool removed, int version) =>
        new() { CompanyCode = Rules.Code(companyCode), Code = Rules.Code(code), Type = (type ?? "").Trim(), Removed = removed, SourceVersion = version };

    public void Apply(string type, bool removed, int version)
    {
        if (version <= SourceVersion) return;
        (Type, Removed, SourceVersion) = ((type ?? "").Trim(), removed, version);
    }
}

public sealed class ActualMonthByKeySpec : SingleResultSpecification<ActualMonth>
{
    public ActualMonthByKeySpec(string company, string account, int year, int month) =>
        Query.Where(b => b.CompanyCode == company && b.Account == account && b.Year == year && b.Month == month);
}

public sealed class ActualMonthsOfCompanySpec : Specification<ActualMonth>
{
    public ActualMonthsOfCompanySpec(string company, int year) => Query.Where(b => b.CompanyCode == company && b.Year == year).AsNoTracking();
}

public sealed class ActualEntryMarkSpec : SingleResultSpecification<ActualEntryMark>
{
    public ActualEntryMarkSpec(string company, string number) => Query.Where(m => m.CompanyCode == company && m.Number == number);
}

public sealed class AccountTypeByCodeSpec : SingleResultSpecification<AccountTypeCopy>
{
    public AccountTypeByCodeSpec(string company, string code) => Query.Where(a => a.CompanyCode == company && a.Code == code);
}

public sealed class AccountTypesOfCompanySpec : Specification<AccountTypeCopy>
{
    public AccountTypesOfCompanySpec(string company) => Query.Where(a => a.CompanyCode == company).AsNoTracking();
}
