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
    public void TheEventsReadSoFarAreTheCompanyItemSalesDeliveryStockAndOrderEvents() =>
        ReportingEvents.Subscriptions.ShouldBe(
        [
            "erp-masterdata.company-changed.v1", "erp-masterdata.item-changed.v1", "erp-finance.sales-posted.v1",
            "erp-inventory.order-delivery.v1", "erp-inventory.stock-posted.v1", "erp-sales.order-changed.v1"
        ]);
}
