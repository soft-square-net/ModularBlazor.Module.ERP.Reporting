namespace ModularBlazor.Module.ERP.Reporting.UseCases;

/// <summary>The events this module reads. It publishes none: it owns no business data and can be rebuilt by replay. The slices R1 to R4 add what they read.</summary>
public static class ReportingEvents
{
    /// <summary>MasterData's companies, to keep this module's copies.</summary>
    public const string CompanyChanged = "erp-masterdata.company-changed.v1";

    /// <summary>MasterData's items, for their names beside the codes (R1).</summary>
    public const string ItemChanged = "erp-masterdata.item-changed.v1";

    /// <summary>Finance's posted invoices and credit notes: revenue, quantity, customer (R1).</summary>
    public const string SalesPosted = "erp-finance.sales-posted.v1";

    /// <summary>Inventory's deliveries against Sales orders: what the goods cost (R1).</summary>
    public const string OrderDelivery = "erp-inventory.order-delivery.v1";

    /// <summary>Inventory's stock documents: the date of a delivery (R1).</summary>
    public const string StockPosted = "erp-inventory.stock-posted.v1";

    /// <summary>Sales' orders: the customer of a delivery (R1).</summary>
    public const string SalesOrderChanged = "erp-sales.order-changed.v1";

    /// <summary>Finance's bank accounts: which ledger account holds each one's balance (R2).</summary>
    public const string BankAccountChanged = "erp-finance.bank-account-changed.v1";

    /// <summary>Finance's posted journal entries: running totals per ledger account, so the bank balance (R2).</summary>
    public const string JournalPosted = "erp-finance.journal-posted.v1";

    /// <summary>Finance's posted bills and debit notes: what is owed to suppliers and when (R2).</summary>
    public const string PurchasePosted = "erp-finance.purchase-posted.v1";

    /// <summary>Finance's posted receipts and payments: what they settled (R2).</summary>
    public const string TreasuryPosted = "erp-finance.treasury-posted.v1";

    /// <summary>Payroll's request to book a run: the run's date and net pay due (R2). Other modules' posting requests are not read.</summary>
    public const string PayrollPostingRequested = "erp-payroll.posting-requested.v1";

    /// <summary>Payroll's booked runs, totalled per department: gross, employer insurance, net and headcount, never a person's pay (R3).</summary>
    public const string PayrollRunPosted = "erp-payroll.run-posted.v1";

    /// <summary>FixedAssets' booked depreciation runs, totalled per asset class, never an asset's own figures (phase 11).</summary>
    public const string DepreciationPosted = "erp-fixedassets.depreciation-posted.v1";

    /// <summary>Expenses' booked claims, totalled per category, for the expenses tile.</summary>
    public const string ClaimPosted = "erp-expenses.claim-posted.v1";

    /// <summary>Budgeting's budgets after a move: the status and the plan per month, for the budget tile.</summary>
    public const string BudgetStatusChanged = "erp-budgeting.status-changed.v1";

    /// <summary>Manufacturing's work orders after a move: status, quantities and the cost so far, for the production tile.</summary>
    public const string OrderChanged = "erp-manufacturing.order-changed.v1";

    /// <summary>Finance's chart of accounts: only the type of an account, to tell expenses from the rest (budget tile).</summary>
    public const string AccountChanged = "erp-finance.account-changed.v1";

    /// <summary>Projects' projects after a change (status, hours approved, a claim or bill booked, an invoice posted or credited): cost and billed by month, for the projects tile.</summary>
    public const string ProjectChanged = "erp-projects.project-changed.v1";

    /// <summary>Consolidation's runs after they are made final or reopened: the group's profit, for the Group tile of the parent company.</summary>
    public const string GroupRunChanged = "erp-consolidation.run-changed.v1";

    /// <summary>Tax's VAT returns after they are filed or amended: the period's totals, for the Tax tile.</summary>
    public const string TaxReturnFiled = "erp-tax.return-filed.v1";

    /// <summary>Finance's bank statements after they are signed off or reopened: the period, the closing balance and the difference, for the Bank tile.</summary>
    public const string BankReconciled = "erp-finance.bank-reconciled.v1";

    /// <summary>CRM's opportunities: the open pipeline, its amount and weighted amount (R4).</summary>
    public const string OpportunityChanged = "erp-crm.opportunity-changed.v1";

    /// <summary>The patterns this module handles (the manifest's <c>Subscriptions</c>).</summary>
    public static IReadOnlyList<string> Subscriptions { get; } = 
        [CompanyChanged, ItemChanged, SalesPosted, OrderDelivery, StockPosted, SalesOrderChanged, BankAccountChanged, JournalPosted, PurchasePosted, TreasuryPosted, PayrollPostingRequested, PayrollRunPosted, OpportunityChanged, DepreciationPosted, ClaimPosted, BudgetStatusChanged, AccountChanged, OrderChanged, ProjectChanged, GroupRunChanged, TaxReturnFiled, BankReconciled];
}
