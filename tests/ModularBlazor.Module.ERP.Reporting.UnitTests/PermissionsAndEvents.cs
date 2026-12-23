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
    public void OnlyTheCompanyEventIsReadSoFar() =>
        ReportingEvents.Subscriptions.ShouldBe(["erp-masterdata.company-changed.v1"]);
}
