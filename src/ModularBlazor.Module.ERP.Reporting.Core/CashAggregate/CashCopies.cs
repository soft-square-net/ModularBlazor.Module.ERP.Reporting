namespace ModularBlazor.Module.ERP.Reporting.Core.CashAggregate;

/// <summary>The two sides of the open items: what customers owe (sales) and what is owed to suppliers (purchase).</summary>
public static class OpenSides
{
    public const string Sales = "sales";
    public const string Purchase = "purchase";

    /// <summary>The side a document kind belongs to; null for a kind that is none of the four.</summary>
    public static string? OfKind(string kind) => kind switch
    {
        "invoice" or "credit-note" => Sales,
        "bill" or "debit-note" => Purchase,
        _ => null
    };

    /// <summary>A credit note or a debit note reduces another document.</summary>
    public static bool IsNote(string kind) => kind is "credit-note" or "debit-note";
}

/// <summary>A bank account or cash box and the ledger account that holds its balance (from <c>erp-finance.bank-account-changed.v1</c>). Takes only a newer version.</summary>
public sealed class BankAccountCopy : AggregateRoot<int>, ITenantOwned
{
    private BankAccountCopy() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public string LedgerAccount { get; private set; } = "";
    public bool IsActive { get; private set; }
    public int SourceVersion { get; private set; }

    public static BankAccountCopy Create(string companyCode, string code, string nameEn, string nameAr, string ledgerAccount, bool isActive, int version) =>
        new()
        {
            CompanyCode = Rules.Code(companyCode), Code = Rules.Code(code), NameEn = Rules.Text(nameEn, Rules.NameMaxLength) ?? "", NameAr = Rules.Text(nameAr, Rules.NameMaxLength) ?? "",
            LedgerAccount = Rules.Code(ledgerAccount), IsActive = isActive, SourceVersion = version
        };

    public void Apply(string nameEn, string nameAr, string ledgerAccount, bool isActive, int version)
    {
        if (version <= SourceVersion) return;
        (NameEn, NameAr, LedgerAccount, IsActive, SourceVersion) =
            (Rules.Text(nameEn, Rules.NameMaxLength) ?? "", Rules.Text(nameAr, Rules.NameMaxLength) ?? "", Rules.Code(ledgerAccount), isActive, version);
    }
}

/// <summary>
/// The running debit and credit totals of one ledger account of a company, added up from the posted journal entries (<c>erp-finance.journal-posted.v1</c>).
/// The lines themselves are not kept. The balance of a bank account is <c>Debit - Credit</c> of its ledger account.
/// </summary>
public sealed class LedgerBalance : AggregateRoot<int>, ITenantOwned
{
    private LedgerBalance() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string Account { get; private set; } = "";
    public decimal Debit { get; private set; }
    public decimal Credit { get; private set; }

    public decimal Balance => Debit - Credit;

    public static LedgerBalance Create(string companyCode, string account, decimal debit, decimal credit) =>
        new() { CompanyCode = Rules.Code(companyCode), Account = Rules.Code(account), Debit = debit, Credit = credit };

    public void Add(decimal debit, decimal credit) => (Debit, Credit) = (Debit + debit, Credit + credit);
}

/// <summary>A journal entry already added to <see cref="LedgerBalance"/>, so the same entry arriving twice counts once.</summary>
public sealed class JournalEntryMark : AggregateRoot<int>, ITenantOwned
{
    private JournalEntryMark() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string Number { get; private set; } = "";

    public static JournalEntryMark Create(string companyCode, string number) => new() { CompanyCode = Rules.Code(companyCode), Number = (number ?? "").Trim() };
}

/// <summary>
/// A posted invoice, credit note, bill or debit note as the cash flow forecast needs it (from <c>erp-finance.sales-posted.v1</c> and <c>purchase-posted.v1</c>):
/// one row per (company, kind, number), the amount always positive (the kind says which way it goes). <c>OriginalNumber</c> is the document a note reduces.
/// </summary>
public sealed class OpenItemRow : AggregateRoot<int>, ITenantOwned
{
    private OpenItemRow() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string Side { get; private set; } = "";
    public string Kind { get; private set; } = "";
    public string Number { get; private set; } = "";
    public string PartyCode { get; private set; } = "";
    public string? PartyNameEn { get; private set; }
    public string? PartyNameAr { get; private set; }
    public DateOnly DueDate { get; private set; }
    public decimal Gross { get; private set; }
    public string Currency { get; private set; } = "";
    public string? OriginalNumber { get; private set; }

    public static OpenItemRow Create(
        string companyCode, string kind, string number, string partyCode, string? partyNameEn, string? partyNameAr, DateOnly dueDate, decimal gross, string currency, string? originalNumber)
    {
        kind = (kind ?? "").Trim().ToLowerInvariant();
        var side = OpenSides.OfKind(kind) ?? throw new DomainException($"'{kind}' is not an invoice, credit note, bill or debit note.");
        return new()
        {
            CompanyCode = Rules.Code(companyCode), Side = side, Kind = kind, Number = (number ?? "").Trim(), PartyCode = Rules.Code(partyCode),
            PartyNameEn = Rules.Text(partyNameEn, Rules.NameMaxLength), PartyNameAr = Rules.Text(partyNameAr, Rules.NameMaxLength), DueDate = dueDate, Gross = Math.Abs(gross),
            Currency = Rules.Code(currency), OriginalNumber = Rules.Text(originalNumber, Rules.NumberMaxLength)
        };
    }
}

/// <summary>
/// What a posted receipt or payment settled of one document (from <c>erp-finance.treasury-posted.v1</c>): one row per (company, treasury number, document number).
/// A receipt settles sales documents, a payment purchase documents. What no document took (an advance) is not kept.
/// </summary>
public sealed class SettlementRow : AggregateRoot<int>, ITenantOwned
{
    private SettlementRow() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string TreasuryNumber { get; private set; } = "";
    public string Side { get; private set; } = "";
    public string DocumentNumber { get; private set; } = "";
    public decimal Amount { get; private set; }

    public static SettlementRow Create(string companyCode, string treasuryNumber, string side, string documentNumber, decimal amount) =>
        new() { CompanyCode = Rules.Code(companyCode), TreasuryNumber = (treasuryNumber ?? "").Trim(), Side = side, DocumentNumber = (documentNumber ?? "").Trim(), Amount = amount };
}

/// <summary>
/// The net pay due of a payroll run (from <c>erp-payroll.posting-requested.v1</c>, document type <c>payroll-run</c>): the latest attempt per (company, document id).
/// Never an employee's pay: the request carries only the company's total of the role <c>net-pay-due</c>.
/// </summary>
public sealed class PayrollRunCopy : AggregateRoot<int>, ITenantOwned
{
    private PayrollRunCopy() { } // EF Core

    public string TenantId { get; set; } = "";
    public string CompanyCode { get; private set; } = "";
    public string DocumentId { get; private set; } = "";
    public DateOnly Date { get; private set; }
    public decimal NetPay { get; private set; }
    public string Currency { get; private set; } = "";
    public int Attempt { get; private set; }

    public static PayrollRunCopy Create(string companyCode, string documentId, DateOnly date, decimal netPay, string currency, int attempt) =>
        new() { CompanyCode = Rules.Code(companyCode), DocumentId = (documentId ?? "").Trim(), Date = date, NetPay = netPay, Currency = Rules.Code(currency), Attempt = attempt };

    /// <summary>A later attempt replaces the earlier one; the same or an older attempt changes nothing.</summary>
    public void Apply(DateOnly date, decimal netPay, string currency, int attempt)
    {
        if (attempt <= Attempt) return;
        (Date, NetPay, Currency, Attempt) = (date, netPay, Rules.Code(currency), attempt);
    }
}

public sealed class BankAccountCopyByCodeSpec : SingleResultSpecification<BankAccountCopy>
{
    public BankAccountCopyByCodeSpec(string company, string code) => Query.Where(b => b.CompanyCode == company && b.Code == code);
}

public sealed class BankAccountCopiesOfCompanySpec : Specification<BankAccountCopy>
{
    public BankAccountCopiesOfCompanySpec(string company) => Query.Where(b => b.CompanyCode == company);
}

public sealed class LedgerBalanceByAccountSpec : SingleResultSpecification<LedgerBalance>
{
    public LedgerBalanceByAccountSpec(string company, string account) => Query.Where(b => b.CompanyCode == company && b.Account == account);
}

public sealed class LedgerBalancesOfCompanySpec : Specification<LedgerBalance>
{
    public LedgerBalancesOfCompanySpec(string company) => Query.Where(b => b.CompanyCode == company);
}

public sealed class JournalEntryMarkSpec : SingleResultSpecification<JournalEntryMark>
{
    public JournalEntryMarkSpec(string company, string number) => Query.Where(m => m.CompanyCode == company && m.Number == number);
}

public sealed class OpenItemByKeySpec : SingleResultSpecification<OpenItemRow>
{
    public OpenItemByKeySpec(string company, string kind, string number) => Query.Where(r => r.CompanyCode == company && r.Kind == kind && r.Number == number);
}

public sealed class OpenItemsOfCompanySpec : Specification<OpenItemRow>
{
    public OpenItemsOfCompanySpec(string company) => Query.Where(r => r.CompanyCode == company);
}

public sealed class SettlementsOfTreasurySpec : Specification<SettlementRow>
{
    public SettlementsOfTreasurySpec(string company, string side, string treasuryNumber) => Query.Where(s => s.CompanyCode == company && s.Side == side && s.TreasuryNumber == treasuryNumber);
}

public sealed class SettlementsOfCompanySpec : Specification<SettlementRow>
{
    public SettlementsOfCompanySpec(string company) => Query.Where(s => s.CompanyCode == company);
}

public sealed class PayrollRunByIdSpec : SingleResultSpecification<PayrollRunCopy>
{
    public PayrollRunByIdSpec(string company, string documentId) => Query.Where(r => r.CompanyCode == company && r.DocumentId == documentId);
}

public sealed class PayrollRunsOfCompanySpec : Specification<PayrollRunCopy>
{
    public PayrollRunsOfCompanySpec(string company) => Query.Where(r => r.CompanyCode == company);
}
