using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Infrastructure;
using ModularBlazor.Module.ERP.Reporting.UseCases;
using ModularBlazor.Module.ERP.Reporting.UseCases.Companies;
using ModularBlazor.Module.ERP.Reporting.UseCases.Cash;
using ModularBlazor.Module.ERP.Reporting.UseCases.Dashboard;
using ModularBlazor.Module.ERP.Reporting.UseCases.Payroll;
using ModularBlazor.Module.ERP.Reporting.UseCases.Pipeline;
using ModularBlazor.Module.ERP.Reporting.UseCases.Sales;

namespace ModularBlazor.Module.ERP.Reporting.Web.Configurations;

public static class ServiceConfigs
{
    public static IServiceCollection AddServiceConfigs(this IServiceCollection services, IConfiguration settings)
    {
        services.Configure<ReportingOptions>(settings.GetSection("Reporting"));
        services.AddInfrastructureServices();
        services.AddScoped<CompanyDirectory>();
        services.AddScoped<CompanyAccess>();
        services.AddScoped<SalesReportService>();
        services.AddScoped<CashFlowService>();
        services.AddScoped<PayrollCostService>();
        services.AddScoped<DashboardService>();
        services.TryAddSingleton(TimeProvider.System);

        // Integration event handlers, by pattern; the same patterns are the manifest's Subscriptions.
        services.AddIntegrationHandler<CompanyChangedHandler>(ReportingEvents.CompanyChanged);
        services.AddIntegrationHandler<ItemChangedHandler>(ReportingEvents.ItemChanged);
        services.AddIntegrationHandler<SalesPostedHandler>(ReportingEvents.SalesPosted);
        services.AddIntegrationHandler<OrderDeliveryHandler>(ReportingEvents.OrderDelivery);
        services.AddIntegrationHandler<StockPostedHandler>(ReportingEvents.StockPosted);
        services.AddIntegrationHandler<OrderChangedHandler>(ReportingEvents.SalesOrderChanged);
        // R2: the cash flow forecast. SalesDueHandler reads the same event as SalesPostedHandler (the platform runs every handler whose pattern matches).
        services.AddIntegrationHandler<BankAccountChangedHandler>(ReportingEvents.BankAccountChanged);
        services.AddIntegrationHandler<JournalPostedHandler>(ReportingEvents.JournalPosted);
        services.AddIntegrationHandler<SalesDueHandler>(ReportingEvents.SalesPosted);
        services.AddIntegrationHandler<PurchaseDueHandler>(ReportingEvents.PurchasePosted);
        services.AddIntegrationHandler<TreasuryPostedHandler>(ReportingEvents.TreasuryPosted);
        services.AddIntegrationHandler<PayrollPostingHandler>(ReportingEvents.PayrollPostingRequested);
        // R3: payroll cost per department.
        services.AddIntegrationHandler<RunPostedHandler>(ReportingEvents.PayrollRunPosted);
        services.AddIntegrationHandler<UseCases.Depreciation.DepreciationPostedHandler>(ReportingEvents.DepreciationPosted);
        services.AddIntegrationHandler<UseCases.Expenses.ClaimPostedHandler>(ReportingEvents.ClaimPosted);
        // Phase 13: the budget tile (the plan from Budgeting, the actual from Finance's entries by month, and the account types).
        services.AddIntegrationHandler<UseCases.Budgets.BudgetStatusChangedHandler>(ReportingEvents.BudgetStatusChanged);
        services.AddIntegrationHandler<UseCases.Budgets.ActualEntryPostedHandler>(ReportingEvents.JournalPosted);
        services.AddIntegrationHandler<UseCases.Budgets.AccountTypeChangedHandler>(ReportingEvents.AccountChanged);
        // Phase 14: the production tile (orders from Manufacturing).
        services.AddIntegrationHandler<UseCases.Production.OrderChangedHandler>(ReportingEvents.OrderChanged);

        // Phase 15: the projects tile (projects from Projects).
        services.AddIntegrationHandler<UseCases.ProjectTile.ProjectChangedHandler>(ReportingEvents.ProjectChanged);
        // Phase 16: the Group tile (runs from Consolidation, shown on the parent company's dashboard).
        services.AddIntegrationHandler<UseCases.GroupTile.RunChangedHandler>(ReportingEvents.GroupRunChanged);

        // Phase 17: the Tax tile (filed VAT returns from Tax).
        services.AddIntegrationHandler<UseCases.TaxTile.ReturnFiledHandler>(ReportingEvents.TaxReturnFiled);
        services.AddIntegrationHandler<UseCases.BankTile.BankReconciledHandler>(ReportingEvents.BankReconciled);
        // R4: the dashboard's pipeline tile.
        services.AddIntegrationHandler<OpportunityChangedHandler>(ReportingEvents.OpportunityChanged);

        services.AddMediatorSourceGen();
        return services;
    }
}
