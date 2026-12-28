using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.BudgetAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.CashAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.DepreciationAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.ExpenseAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.GroupRunAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.BankReconciliationAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.TaxReturnAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PayrollAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PipelineAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.ProductionAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.ProjectAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.SalesAggregate;

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data.Config;

public sealed class CompanyCopyConfiguration : IEntityTypeConfiguration<CompanyCopy>
{
    public void Configure(EntityTypeBuilder<CompanyCopy> company)
    {
        company.ToTable("companies");
        company.Property(c => c.Code).HasMaxLength(Rules.CompanyCodeMaxLength);
        company.Property(c => c.NameEn).HasMaxLength(Rules.NameMaxLength);
        company.Property(c => c.NameAr).HasMaxLength(Rules.NameMaxLength);
        company.Property(c => c.BaseCurrency).HasMaxLength(3);
        company.HasIndex(c => new { c.TenantId, c.Code }).IsUnique();
    }
}

public sealed class SaleRowConfiguration : IEntityTypeConfiguration<SaleRow>
{
    public void Configure(EntityTypeBuilder<SaleRow> row)
    {
        row.ToTable("sale_rows");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.Kind).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.Number).HasMaxLength(Rules.NumberMaxLength);
        row.Property(r => r.PartyCode).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.PartyNameEn).HasMaxLength(Rules.NameMaxLength);
        row.Property(r => r.PartyNameAr).HasMaxLength(Rules.NameMaxLength);
        row.Property(r => r.Currency).HasMaxLength(3);
        row.Property(r => r.ItemCode).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.Quantity).HasPrecision(19, 4);
        row.Property(r => r.Net).HasPrecision(19, 4);
        // The same document twice is one set of rows.
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Kind, r.Number, r.Line }).IsUnique();
        // What the report reads: a company's rows in a period.
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Date });
    }
}

public sealed class DeliveryCostRowConfiguration : IEntityTypeConfiguration<DeliveryCostRow>
{
    public void Configure(EntityTypeBuilder<DeliveryCostRow> row)
    {
        row.ToTable("delivery_cost_rows");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.DocumentNumber).HasMaxLength(Rules.NumberMaxLength);
        row.Property(r => r.OrderNumber).HasMaxLength(Rules.NumberMaxLength);
        row.Property(r => r.ItemCode).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.Reverses).HasMaxLength(Rules.NumberMaxLength);
        row.Property(r => r.Quantity).HasPrecision(19, 4);
        row.Property(r => r.UnitCost).HasPrecision(19, 6);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.DocumentNumber, r.Line }).IsUnique();
    }
}

public sealed class OrderCustomerCopyConfiguration : IEntityTypeConfiguration<OrderCustomerCopy>
{
    public void Configure(EntityTypeBuilder<OrderCustomerCopy> order)
    {
        order.ToTable("order_customers");
        order.Property(o => o.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        order.Property(o => o.OrderNumber).HasMaxLength(Rules.NumberMaxLength);
        order.Property(o => o.CustomerCode).HasMaxLength(Rules.CodeMaxLength);
        order.HasIndex(o => new { o.TenantId, o.CompanyCode, o.OrderNumber }).IsUnique();
    }
}

public sealed class StockDocumentCopyConfiguration : IEntityTypeConfiguration<StockDocumentCopy>
{
    public void Configure(EntityTypeBuilder<StockDocumentCopy> document)
    {
        document.ToTable("stock_documents");
        document.Property(d => d.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        document.Property(d => d.Number).HasMaxLength(Rules.NumberMaxLength);
        document.Property(d => d.Kind).HasMaxLength(Rules.CodeMaxLength);
        document.Property(d => d.Value).HasPrecision(19, 4);
        document.HasIndex(d => new { d.TenantId, d.CompanyCode, d.Number }).IsUnique();
    }
}

public sealed class ItemCopyConfiguration : IEntityTypeConfiguration<ItemCopy>
{
    public void Configure(EntityTypeBuilder<ItemCopy> item)
    {
        item.ToTable("items");
        item.Property(i => i.Code).HasMaxLength(Rules.CodeMaxLength);
        item.Property(i => i.NameEn).HasMaxLength(Rules.NameMaxLength);
        item.Property(i => i.NameAr).HasMaxLength(Rules.NameMaxLength);
        item.HasIndex(i => new { i.TenantId, i.Code }).IsUnique();
    }
}

public sealed class BankAccountCopyConfiguration : IEntityTypeConfiguration<BankAccountCopy>
{
    public void Configure(EntityTypeBuilder<BankAccountCopy> bank)
    {
        bank.ToTable("bank_accounts");
        bank.Property(b => b.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        bank.Property(b => b.Code).HasMaxLength(Rules.CodeMaxLength);
        bank.Property(b => b.NameEn).HasMaxLength(Rules.NameMaxLength);
        bank.Property(b => b.NameAr).HasMaxLength(Rules.NameMaxLength);
        bank.Property(b => b.LedgerAccount).HasMaxLength(Rules.CodeMaxLength);
        bank.HasIndex(b => new { b.TenantId, b.CompanyCode, b.Code }).IsUnique();
    }
}

public sealed class LedgerBalanceConfiguration : IEntityTypeConfiguration<LedgerBalance>
{
    public void Configure(EntityTypeBuilder<LedgerBalance> balance)
    {
        balance.ToTable("ledger_balances");
        balance.Property(b => b.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        balance.Property(b => b.Account).HasMaxLength(Rules.CodeMaxLength);
        balance.Property(b => b.Debit).HasPrecision(19, 4);
        balance.Property(b => b.Credit).HasPrecision(19, 4);
        balance.Ignore(b => b.Balance);
        balance.HasIndex(b => new { b.TenantId, b.CompanyCode, b.Account }).IsUnique();
    }
}

public sealed class JournalEntryMarkConfiguration : IEntityTypeConfiguration<JournalEntryMark>
{
    public void Configure(EntityTypeBuilder<JournalEntryMark> mark)
    {
        mark.ToTable("journal_entries");
        mark.Property(m => m.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        mark.Property(m => m.Number).HasMaxLength(Rules.NumberMaxLength);
        // The same entry twice is added to the totals once.
        mark.HasIndex(m => new { m.TenantId, m.CompanyCode, m.Number }).IsUnique();
    }
}

public sealed class OpenItemRowConfiguration : IEntityTypeConfiguration<OpenItemRow>
{
    public void Configure(EntityTypeBuilder<OpenItemRow> row)
    {
        row.ToTable("open_items");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.Side).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.Kind).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.Number).HasMaxLength(Rules.NumberMaxLength);
        row.Property(r => r.PartyCode).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.PartyNameEn).HasMaxLength(Rules.NameMaxLength);
        row.Property(r => r.PartyNameAr).HasMaxLength(Rules.NameMaxLength);
        row.Property(r => r.Currency).HasMaxLength(3);
        row.Property(r => r.OriginalNumber).HasMaxLength(Rules.NumberMaxLength);
        row.Property(r => r.Gross).HasPrecision(19, 4);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Kind, r.Number }).IsUnique();
    }
}

public sealed class SettlementRowConfiguration : IEntityTypeConfiguration<SettlementRow>
{
    public void Configure(EntityTypeBuilder<SettlementRow> row)
    {
        row.ToTable("settlements");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.TreasuryNumber).HasMaxLength(Rules.NumberMaxLength);
        row.Property(r => r.Side).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.DocumentNumber).HasMaxLength(Rules.NumberMaxLength);
        row.Property(r => r.Amount).HasPrecision(19, 4);
        // The same receipt or payment twice settles once.
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Side, r.TreasuryNumber, r.DocumentNumber }).IsUnique();
    }
}

public sealed class PayrollRunCopyConfiguration : IEntityTypeConfiguration<PayrollRunCopy>
{
    public void Configure(EntityTypeBuilder<PayrollRunCopy> run)
    {
        run.ToTable("payroll_runs");
        run.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        run.Property(r => r.DocumentId).HasMaxLength(Rules.NumberMaxLength);
        run.Property(r => r.Currency).HasMaxLength(3);
        run.Property(r => r.NetPay).HasPrecision(19, 4);
        run.HasIndex(r => new { r.TenantId, r.CompanyCode, r.DocumentId }).IsUnique();
    }
}

public sealed class OpportunityCopyConfiguration : IEntityTypeConfiguration<OpportunityCopy>
{
    public void Configure(EntityTypeBuilder<OpportunityCopy> opportunity)
    {
        opportunity.ToTable("opportunities");
        opportunity.Property(o => o.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        opportunity.Property(o => o.StageKind).HasMaxLength(10);
        opportunity.Property(o => o.Currency).HasMaxLength(3);
        opportunity.Property(o => o.Amount).HasPrecision(19, 4);
        opportunity.Property(o => o.Weighted).HasPrecision(19, 4);
        opportunity.Ignore(o => o.IsOpen);
        opportunity.HasIndex(o => new { o.TenantId, o.CompanyCode, o.Key }).IsUnique();
    }
}

public sealed class DepreciationRowConfiguration : IEntityTypeConfiguration<DepreciationRow>
{
    public void Configure(EntityTypeBuilder<DepreciationRow> row)
    {
        row.ToTable("depreciation_rows");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.ClassCode).HasMaxLength(20);
        row.Property(r => r.Currency).HasMaxLength(3);
        row.Property(r => r.EntryNumber).HasMaxLength(50);
        row.Property(r => r.Amount).HasPrecision(19, 4);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Year, r.Month, r.ClassCode }).IsUnique();
    }
}

public sealed class ExpenseRowConfiguration : IEntityTypeConfiguration<ExpenseRow>
{
    public void Configure(EntityTypeBuilder<ExpenseRow> row)
    {
        row.ToTable("expense_rows");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.CategoryCode).HasMaxLength(20);
        row.Property(r => r.Currency).HasMaxLength(3);
        row.Property(r => r.EntryNumber).HasMaxLength(50);
        row.Property(r => r.Amount).HasPrecision(19, 4);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.ClaimId, r.CategoryCode }).IsUnique();
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Date });
    }
}

public sealed class ProductionOrderRowConfiguration : IEntityTypeConfiguration<ProductionOrderRow>
{
    public void Configure(EntityTypeBuilder<ProductionOrderRow> row)
    {
        row.ToTable("production_order_rows");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.Number).HasMaxLength(30);
        row.Property(r => r.ItemCode).HasMaxLength(50);
        row.Property(r => r.Status).HasMaxLength(20);
        row.Property(r => r.Currency).HasMaxLength(3);
        row.Property(r => r.Quantity).HasPrecision(19, 4);
        row.Property(r => r.ReceivedQuantity).HasPrecision(19, 4);
        row.Property(r => r.IssuedMaterials).HasPrecision(19, 4);
        row.Property(r => r.ActualOperations).HasPrecision(19, 4);
        row.Ignore(r => r.Cost);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Number }).IsUnique();
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Status });
    }
}

public sealed class BudgetPlanRowConfiguration : IEntityTypeConfiguration<BudgetPlanRow>
{
    public void Configure(EntityTypeBuilder<BudgetPlanRow> row)
    {
        row.ToTable("budget_plan_rows");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.Name).HasMaxLength(Rules.NameMaxLength);
        row.Property(r => r.Status).HasMaxLength(20);
        row.Property(r => r.Currency).HasMaxLength(3);
        row.Property(r => r.Revenue).HasPrecision(19, 4);
        row.Property(r => r.Expense).HasPrecision(19, 4);
        row.Ignore(r => r.IsApproved);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.BudgetId, r.Month }).IsUnique();
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Year });
    }
}

public sealed class ActualMonthConfiguration : IEntityTypeConfiguration<ActualMonth>
{
    public void Configure(EntityTypeBuilder<ActualMonth> row)
    {
        row.ToTable("actual_months");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.Account).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.Debit).HasPrecision(19, 4);
        row.Property(r => r.Credit).HasPrecision(19, 4);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Year, r.Month, r.Account }).IsUnique();
    }
}

public sealed class ActualEntryMarkConfiguration : IEntityTypeConfiguration<ActualEntryMark>
{
    public void Configure(EntityTypeBuilder<ActualEntryMark> row)
    {
        row.ToTable("actual_entry_marks");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.Number).HasMaxLength(Rules.NumberMaxLength);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Number }).IsUnique();
    }
}

public sealed class AccountTypeCopyConfiguration : IEntityTypeConfiguration<AccountTypeCopy>
{
    public void Configure(EntityTypeBuilder<AccountTypeCopy> row)
    {
        row.ToTable("account_types");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.Code).HasMaxLength(Rules.CodeMaxLength);
        row.Property(r => r.Type).HasMaxLength(20);
        row.Ignore(r => r.IsExpense);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Code }).IsUnique();
    }
}

public sealed class PayrollCostRowConfiguration : IEntityTypeConfiguration<PayrollCostRow>
{
    public void Configure(EntityTypeBuilder<PayrollCostRow> row)
    {
        row.ToTable("payroll_cost_rows");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.DepartmentKey).HasMaxLength(36);
        row.Property(r => r.DepartmentPath).HasMaxLength(500);
        row.Property(r => r.Currency).HasMaxLength(3);
        foreach (var money in new[] { nameof(PayrollCostRow.Gross), nameof(PayrollCostRow.EmployerInsurance), nameof(PayrollCostRow.EmployeeInsurance), nameof(PayrollCostRow.IncomeTax),
                     nameof(PayrollCostRow.Deductions), nameof(PayrollCostRow.NetPay) })
            row.Property(money).HasPrecision(19, 4);
        row.Ignore(r => r.TotalCost);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Year, r.Month, r.DepartmentKey }).IsUnique();
    }
}

public sealed class ProjectRowConfiguration : IEntityTypeConfiguration<ProjectRow>
{
    public void Configure(EntityTypeBuilder<ProjectRow> row)
    {
        row.ToTable("project_rows");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.ProjectCode).HasMaxLength(20);
        row.Property(r => r.Status).HasMaxLength(20);
        row.Property(r => r.BillingType).HasMaxLength(20);
        row.Property(r => r.Currency).HasMaxLength(3);
        row.Property(r => r.MonthsJson).IsRequired();
        row.Ignore(r => r.Months);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.ProjectCode }).IsUnique();
    }
}

public sealed class GroupRunRowConfiguration : IEntityTypeConfiguration<GroupRunRow>
{
    public void Configure(EntityTypeBuilder<GroupRunRow> row)
    {
        row.ToTable("group_run_rows");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.GroupCode).HasMaxLength(20);
        row.Property(r => r.Status).HasMaxLength(20);
        row.Property(r => r.Currency).HasMaxLength(3);
        row.Property(r => r.Revenue).HasPrecision(18, 2);
        row.Property(r => r.Expenses).HasPrecision(18, 2);
        row.Property(r => r.Profit).HasPrecision(18, 2);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.GroupCode, r.Year, r.Month }).IsUnique();
    }
}

public sealed class TaxReturnRowConfiguration : IEntityTypeConfiguration<TaxReturnRow>
{
    public void Configure(EntityTypeBuilder<TaxReturnRow> row)
    {
        row.ToTable("tax_return_rows");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.Frequency).HasMaxLength(20);
        row.Property(r => r.Status).HasMaxLength(20);
        row.Property(r => r.Output).HasPrecision(18, 2);
        row.Property(r => r.Input).HasPrecision(18, 2);
        row.Property(r => r.Payable).HasPrecision(18, 2);
        row.Property(r => r.CarriedOut).HasPrecision(18, 2);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.Year, r.Period }).IsUnique();
    }
}

public sealed class BankReconciliationRowConfiguration : IEntityTypeConfiguration<BankReconciliationRow>
{
    public void Configure(EntityTypeBuilder<BankReconciliationRow> row)
    {
        row.ToTable("bank_reconciliation_rows");
        row.Property(r => r.CompanyCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.BankAccountCode).HasMaxLength(Rules.CompanyCodeMaxLength);
        row.Property(r => r.ClosingBalance).HasPrecision(18, 2);
        row.Property(r => r.Difference).HasPrecision(18, 2);
        row.HasIndex(r => new { r.TenantId, r.CompanyCode, r.StatementId }).IsUnique();
    }
}
