using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.ProjectAggregate;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.ProjectTile;

/// <summary>Projects' <c>erp-projects.project-changed.v1</c> as this module reads it: only the members the tile uses. <c>Version</c> is the UTC ticks of when Projects worked the figures out.</summary>
public sealed record ProjectChanged(string CompanyCode, string ProjectCode, string Status, string BillingType, string Currency, long Version, IReadOnlyList<ProjectMonthFigure>? Months);

/// <summary>Keeps one row per project; a newer send replaces it. The platform saves with the inbox row, so this changes tracked rows and never saves.</summary>
public sealed class ProjectChangedHandler(IRepository<ProjectRow> rows) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<ProjectChanged>();
        var company = Rules.Code(e.CompanyCode);
        var project = (e.ProjectCode ?? "").Trim().ToUpperInvariant();
        if (company.Length == 0 || project.Length == 0) return;
        if (await rows.FirstOrDefaultAsync(new ProjectRowByCodeSpec(company, project), ct) is { } held) held.Apply(e.Status, e.BillingType, e.Currency, e.Months, e.Version);
        else await rows.AddAsync(ProjectRow.Create(company, project, e.Status, e.BillingType, e.Currency, e.Months, e.Version), ct);
    }
}
