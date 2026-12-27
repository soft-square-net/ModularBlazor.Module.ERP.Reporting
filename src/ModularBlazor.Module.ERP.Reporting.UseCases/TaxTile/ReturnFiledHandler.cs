using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.TaxReturnAggregate;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.TaxTile;

/// <summary>Tax's <c>erp-tax.return-filed.v1</c> as this module reads it: only the members the tile uses. <c>Version</c> is the UTC ticks of the filing.</summary>
public sealed record ReturnFiled(string CompanyCode, int Year, int Period, string Frequency, DateOnly Start, DateOnly End, int Revision, string Status, decimal Output, decimal Input, decimal Payable, decimal CarriedOut, long Version);

/// <summary>Keeps one row per (company, year, period); a newer send replaces it. The platform saves with the inbox row, so this changes tracked rows and never saves.</summary>
public sealed class ReturnFiledHandler(IRepository<TaxReturnRow> rows) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<ReturnFiled>();
        var company = Rules.Code(e.CompanyCode);
        if (company.Length == 0 || e.Year < 2000 || e.Period < 1) return;
        if (await rows.FirstOrDefaultAsync(new TaxReturnRowByKeySpec(company, e.Year, e.Period), ct) is { } held) held.Apply(e.Frequency, e.Start, e.End, e.Revision, e.Status, e.Output, e.Input, e.Payable, e.CarriedOut, e.Version);
        else await rows.AddAsync(TaxReturnRow.Create(company, e.Year, e.Period, e.Frequency, e.Start, e.End, e.Revision, e.Status, e.Output, e.Input, e.Payable, e.CarriedOut, e.Version), ct);
    }
}
