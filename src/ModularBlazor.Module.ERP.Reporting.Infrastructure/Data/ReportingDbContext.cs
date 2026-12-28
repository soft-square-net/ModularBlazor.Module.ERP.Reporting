using System.Reflection;
using Microsoft.EntityFrameworkCore;
using soft.square.net.WebApi.Contracts.Tenancy;
using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.Reporting.Core.CashAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.DepreciationAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.BudgetAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.ExpenseAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.GroupRunAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.BankReconciliationAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.TaxReturnAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PayrollAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PipelineAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.ProductionAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.ProjectAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.SalesAggregate;

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Data;

/// <summary>
/// The module's tenant data: schema "erp_reporting" in each tenant's database (table prefix on engines without schemas). The platform's
/// <see cref="TenantDbContext"/> adds the tenant filter on every <c>ITenantOwned</c> entity, stamps the tenant on save and dispatches domain events.
/// The mappings are the <c>IEntityTypeConfiguration</c> classes in <c>Data/Config</c>; the migrations, one set per engine, are in <c>Data/Migrations/&lt;Provider&gt;</c>.
/// The module publishes no events; the integration tables are here for the inbox the host delivers subscribed events to.
/// </summary>
public sealed class ReportingDbContext(DbContextOptions<ReportingDbContext> options, ITenantContext tenant) : TenantDbContext(options, tenant)
{
    protected override string Schema => "erp_reporting";

    protected override bool UsesIntegrationEvents => true;

    public DbSet<CompanyCopy> Companies => Set<CompanyCopy>();
    public DbSet<SaleRow> SaleRows => Set<SaleRow>();
    public DbSet<DeliveryCostRow> DeliveryCostRows => Set<DeliveryCostRow>();
    public DbSet<OrderCustomerCopy> OrderCustomers => Set<OrderCustomerCopy>();
    public DbSet<StockDocumentCopy> StockDocuments => Set<StockDocumentCopy>();
    public DbSet<ItemCopy> Items => Set<ItemCopy>();
    public DbSet<BankAccountCopy> BankAccounts => Set<BankAccountCopy>();
    public DbSet<LedgerBalance> LedgerBalances => Set<LedgerBalance>();
    public DbSet<JournalEntryMark> JournalEntries => Set<JournalEntryMark>();
    public DbSet<OpenItemRow> OpenItems => Set<OpenItemRow>();
    public DbSet<SettlementRow> Settlements => Set<SettlementRow>();
    public DbSet<PayrollRunCopy> PayrollRuns => Set<PayrollRunCopy>();
    public DbSet<PayrollCostRow> PayrollCostRows => Set<PayrollCostRow>();
    public DbSet<DepreciationRow> DepreciationRows => Set<DepreciationRow>();
    public DbSet<ExpenseRow> ExpenseRows => Set<ExpenseRow>();
    public DbSet<BudgetPlanRow> BudgetPlanRows => Set<BudgetPlanRow>();
    public DbSet<ProductionOrderRow> ProductionOrders => Set<ProductionOrderRow>();
    public DbSet<ProjectRow> Projects => Set<ProjectRow>();
    public DbSet<GroupRunRow> GroupRuns => Set<GroupRunRow>();
    public DbSet<TaxReturnRow> TaxReturns => Set<TaxReturnRow>();
    public DbSet<BankReconciliationRow> BankReconciliations => Set<BankReconciliationRow>();
    public DbSet<ActualMonth> ActualMonths => Set<ActualMonth>();
    public DbSet<ActualEntryMark> ActualEntryMarks => Set<ActualEntryMark>();
    public DbSet<AccountTypeCopy> AccountTypes => Set<AccountTypeCopy>();
    public DbSet<OpportunityCopy> Opportunities => Set<OpportunityCopy>();

    protected override void ConfigureModel(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
}
