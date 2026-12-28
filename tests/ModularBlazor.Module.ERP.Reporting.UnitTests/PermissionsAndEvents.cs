using ModularBlazor.Module.ERP.Reporting.UseCases;

namespace ModularBlazor.Module.ERP.Reporting.UnitTests;

public sealed class PermissionsAndEvents
{
    [Fact]
    public void ThePermissionsAreReadAndExportUnderThePrefix()
    {
        ReportingPermissions.All.Select(p => p.Name).ShouldBe(["erp-reporting.read", "erp-reporting.export"]);
    }

    [Fact]
    public void TheEventsReadSoFarAreTheCompanyItemSalesDeliveryStockOrderCashFlowPayrollPipelineDepreciationExpenseBudgetAccountProductionAndProjectEvents() =>
        ReportingEvents.Subscriptions.ShouldBe(
        [
            "erp-masterdata.company-changed.v1", "erp-masterdata.item-changed.v1", "erp-finance.sales-posted.v1",
            "erp-inventory.order-delivery.v1", "erp-inventory.stock-posted.v1", "erp-sales.order-changed.v1",
            "erp-finance.bank-account-changed.v1", "erp-finance.journal-posted.v1", "erp-finance.purchase-posted.v1", "erp-finance.treasury-posted.v1", "erp-payroll.posting-requested.v1",
            "erp-payroll.run-posted.v1", "erp-crm.opportunity-changed.v1", "erp-fixedassets.depreciation-posted.v1", "erp-expenses.claim-posted.v1",
            "erp-budgeting.status-changed.v1", "erp-finance.account-changed.v1", "erp-manufacturing.order-changed.v1", "erp-projects.project-changed.v1", "erp-consolidation.run-changed.v1", "erp-tax.return-filed.v1", "erp-finance.bank-reconciled.v1"
        ]);
}
