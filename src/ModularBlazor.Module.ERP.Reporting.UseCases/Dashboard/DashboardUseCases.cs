using ModularBlazor.Module.ERP.Reporting.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Reporting.UseCases.Companies;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Dashboard;

/// <summary>One figure on the dashboard. There are none in R0; R4 adds cash, receivables, payables, sales, stock, payroll and pipeline.</summary>
public sealed record DashboardTileDto(string Code, string TitleEn, string TitleAr, string Value, string? DrillTo);

/// <summary>The owner dashboard of a company, in the company's currency. <c>Tiles</c> is empty until R4.</summary>
public sealed record DashboardDto(string CompanyCode, string NameEn, string NameAr, string BaseCurrency, DateTimeOffset GeneratedAt, IReadOnlyList<DashboardTileDto> Tiles);

public sealed record GetDashboardQuery(string Company) : IQuery<Result<DashboardDto>>;

public sealed class GetDashboardHandler(CompanyAccess companies, TimeProvider clock) : IQueryHandler<GetDashboardQuery, Result<DashboardDto>>
{
    public async ValueTask<Result<DashboardDto>> Handle(GetDashboardQuery query, CancellationToken ct)
    {
        // The company exists (the copy, else MasterData as the caller) and the caller holds erp-reporting.read for it.
        var company = await companies.RequireAsync(query.Company, ReportingPermissions.Read, ct);
        if (!company.IsSuccess) return company.As<CompanyCopy, DashboardDto>();
        var c = company.Value;
        return new DashboardDto(c.Code, c.NameEn, c.NameAr, c.BaseCurrency, clock.GetUtcNow(), []);
    }
}
