namespace ModularBlazor.Module.ERP.Reporting.UseCases;

/// <summary>The events this module reads. It publishes none: it owns no business data and can be rebuilt by replay. The slices R1 to R4 add what they read.</summary>
public static class ReportingEvents
{
    /// <summary>MasterData's companies, to keep this module's copies.</summary>
    public const string CompanyChanged = "erp-masterdata.company-changed.v1";

    /// <summary>The patterns this module handles (the manifest's <c>Subscriptions</c>).</summary>
    public static IReadOnlyList<string> Subscriptions { get; } = [CompanyChanged];
}
