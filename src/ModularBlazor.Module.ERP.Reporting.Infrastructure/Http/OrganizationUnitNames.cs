using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using soft.square.net.Organization.Contracts;
using soft.square.net.WebApi.Contracts.Tenancy;
using ModularBlazor.Module.ERP.Reporting.UseCases;

namespace ModularBlazor.Module.ERP.Reporting.Infrastructure.Http;

/// <summary>
/// <see cref="IUnitNames"/> over Organization's local read API, through the gateway, as the caller: Organization decides which units the caller sees. Reporting keeps
/// no copy of unit names (the platform deletes sent events after seven days, so they could not be rebuilt); a report that cannot ask shows the unit's path.
/// </summary>
public sealed class OrganizationUnitNames(HttpClient http, IHttpContextAccessor accessor, ITenantContext tenant, IOptions<ReportingOptions> options,
    ILogger<OrganizationUnitNames> log) : IUnitNames
{
    public const string Route = "/api/organization/";

    public async Task<IReadOnlyDictionary<string, UnitName>> NamesAsync(CancellationToken ct)
    {
        if (!Uri.TryCreate(options.Value.ApiBaseUrl, UriKind.Absolute, out var gateway) || gateway.Scheme is not ("http" or "https"))
            return new Dictionary<string, UnitName>();

        http.BaseAddress = new Uri(gateway.ToString().TrimEnd('/') + Route);
        var incoming = accessor.HttpContext?.Request.Headers;
        if (incoming?.Authorization.ToString() is { Length: > 0 } authorization)
            http.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", authorization);
        var tenantId = incoming?[TenancyNames.Header].ToString() is { Length: > 0 } header ? header : tenant.TenantId;
        if (tenantId is not null) http.DefaultRequestHeaders.TryAddWithoutValidation(TenancyNames.Header, tenantId);

        try
        {
            var units = await new HttpUnitDirectory(http).ListAsync(ct);
            return units.GroupBy(u => u.Id.ToString("D")).ToDictionary(g => g.Key, g => new UnitName(g.First().NameEn, g.First().NameAr));
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or NotSupportedException
                                      || (e is TaskCanceledException && !ct.IsCancellationRequested))
        {
            log.LogWarning(e, "Organization could not be asked for unit names; the report shows paths");
            return new Dictionary<string, UnitName>();
        }
    }
}
