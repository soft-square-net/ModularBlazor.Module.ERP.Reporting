using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.Reporting.Core;
using ModularBlazor.Module.ERP.Reporting.Core.PipelineAggregate;

namespace ModularBlazor.Module.ERP.Reporting.UseCases.Pipeline;

/// <summary><c>erp-crm.opportunity-changed.v1</c>: only the key, stage kind, amounts, currency and version are read.</summary>
public sealed record OpportunityChanged(Guid Key, string CompanyCode, string Currency, decimal Amount, decimal Weighted, string StageKind, int Version);

/// <summary>Keeps each opportunity once; only a newer version changes it, so an older event arriving late changes nothing. The platform saves with the inbox row.</summary>
public sealed class OpportunityChangedHandler(IRepository<OpportunityCopy> opportunities) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var e = envelope.DataAs<OpportunityChanged>();
        var company = Rules.Code(e.CompanyCode);
        if (company.Length == 0 || e.Key == Guid.Empty) return;
        if (await opportunities.FirstOrDefaultAsync(new OpportunityByKeySpec(company, e.Key), ct) is { } copy)
        {
            copy.Apply(e.StageKind, e.Amount, e.Weighted, e.Currency, e.Version);
            return;
        }
        await opportunities.AddAsync(OpportunityCopy.Create(company, e.Key, e.StageKind, e.Amount, e.Weighted, e.Currency, e.Version), ct);
    }
}
