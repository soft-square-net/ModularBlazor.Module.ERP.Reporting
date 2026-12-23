using ModularBlazor.Module.ERP.Reporting.Core.CompanyAggregate;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Companies;

/// <summary>
/// The company check of every report: the company exists (the copy, else MasterData as the caller) <b>and</b> the caller holds the permission for it.
/// A grant is for the whole tenant or for one company (resource scope <c>company:CODE</c>, the scope MasterData's company events carry); a user who holds
/// <c>erp-reporting.read</c> only for company A is refused company B (403), and a tenant-wide grant sees every company.
/// </summary>
public sealed class CompanyAccess(CompanyDirectory companies, IAccessScopes access)
{
    public static string Scope(string companyCode) => $"company:{companyCode}";

    public async Task<Result<CompanyCopy>> RequireAsync(string code, string permission, CancellationToken ct)
    {
        var company = await companies.FindAsync(code, ct);
        if (!company.IsSuccess) return company;
        if (!await access.HasPermissionAsync(permission, [Scope(company.Value.Code)], ct))
            return Result<CompanyCopy>.Forbidden($"You do not have {permission} for company {company.Value.Code}.");
        return company;
    }

    /// <summary>Whether the caller holds the permission for the company (a tenant-wide grant counts). Does not check that the company exists.</summary>
    public Task<bool> HoldsAsync(string permission, string companyCode, CancellationToken ct) => access.HasPermissionAsync(permission, [Scope(companyCode)], ct);
}
