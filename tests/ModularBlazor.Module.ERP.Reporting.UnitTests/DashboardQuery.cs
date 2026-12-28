using Ardalis.Specification;
using ModularBlazor.Module.ERP.Reporting.Core.CashAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PayrollAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.PipelineAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.SalesAggregate;
using ModularBlazor.Module.ERP.Reporting.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.Reporting.UseCases;
using ModularBlazor.Module.ERP.Reporting.UseCases.Companies;
using ModularBlazor.Module.ERP.Reporting.UseCases.Dashboard;
using soft.square.net.WebApi.Contracts.Security;

namespace ModularBlazor.Module.ERP.Reporting.UnitTests;

public sealed class DashboardQuery
{
    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2027, 3, 15, 9, 0, 0, TimeSpan.Zero);
    }

    private static GetDashboardHandler Handler(CompanyCopy? known, CompanyInfo? atMasterData = null, bool allowed = true, Func<string, bool>? only = null)
    {
        var copies = Substitute.For<IRepository<CompanyCopy>>();
        copies.FirstOrDefaultAsync(Arg.Any<ISpecification<CompanyCopy>>(), Arg.Any<CancellationToken>()).Returns(known);
        var lookup = Substitute.For<ICompanyLookup>();
        lookup.FindAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(atMasterData);
        var access = Substitute.For<IAccessScopes>();
        access.HasPermissionAsync(Arg.Any<string>(), Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>()).Returns(call => only is null ? allowed : only(call.ArgAt<string>(0)));
        return new GetDashboardHandler(new DashboardService(
            new CompanyAccess(new CompanyDirectory(copies, lookup), access), Empty<BankAccountCopy>(), Empty<LedgerBalance>(), Empty<OpenItemRow>(), Empty<SettlementRow>(), Empty<SaleRow>(),
            Empty<DeliveryCostRow>(), Empty<StockDocumentCopy>(), Empty<PayrollCostRow>(), Empty<OpportunityCopy>(), Empty<Core.DepreciationAggregate.DepreciationRow>(), Empty<Core.ExpenseAggregate.ExpenseRow>(),
            Empty<Core.BudgetAggregate.BudgetPlanRow>(), Empty<Core.BudgetAggregate.ActualMonth>(), Empty<Core.BudgetAggregate.AccountTypeCopy>(), Empty<Core.ProductionAggregate.ProductionOrderRow>(), Empty<Core.ProjectAggregate.ProjectRow>(), Empty<Core.GroupRunAggregate.GroupRunRow>(), Empty<Core.TaxReturnAggregate.TaxReturnRow>(), Empty<Core.BankReconciliationAggregate.BankReconciliationRow>(), new Clock()));
    }

    /// <summary>A repository with nothing in it (reads return an empty list, "any" is false).</summary>
    private static IReadRepository<T> Empty<T>() where T : class, IAggregateRoot
    {
        var repository = Substitute.For<IReadRepository<T>>();
        repository.ListAsync(Arg.Any<ISpecification<T>>(), Arg.Any<CancellationToken>()).Returns(new List<T>());
        repository.AnyAsync(Arg.Any<ISpecification<T>>(), Arg.Any<CancellationToken>()).Returns(false);
        return repository;
    }

    [Fact]
    public async Task AKnownCompanyGivesItsHeaderAndSevenTilesThatSayNoDataYet()
    {
        var result = await Handler(CompanyCopy.Create("HQ", "Nile Press", "دار النيل", "EGP", true, 1)).Handle(new GetDashboardQuery("hq"), CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        (result.Value.CompanyCode, result.Value.NameEn, result.Value.BaseCurrency).ShouldBe(("HQ", "Nile Press", "EGP"));
        result.Value.Tiles.Select(t => t.Code).ShouldBe(DashboardTiles.Codes);
        result.Value.Tiles.ShouldAllBe(t => !t.HasData && t.Value == DashboardTiles.NoValue && t.DrillTo != null);
        result.Value.GeneratedAt.ShouldBe(new DateTimeOffset(2027, 3, 15, 9, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task ACompanyTheUserHasNoGrantForIsForbidden()
    {
        var result = await Handler(CompanyCopy.Create("HQ", "Nile Press", "دار النيل", "EGP", true, 1), allowed: false).Handle(new GetDashboardQuery("HQ"), CancellationToken.None);

        result.Status.ShouldBe(ResultStatus.Forbidden);
    }

    [Fact]
    public async Task ATileIsShownOnlyToAUserWhoMayReadItsSourceModuleToo()
    {
        var company = CompanyCopy.Create("HQ", "Nile Press", "دار النيل", "EGP", true, 1);
        var onlyFinanceBank = await Handler(company, only: p => p is "erp-reporting.read" or "erp-finance.bank.read").Handle(new GetDashboardQuery("HQ"), CancellationToken.None);
        var reportingOnly = await Handler(company, only: p => p == "erp-reporting.read").Handle(new GetDashboardQuery("HQ"), CancellationToken.None);
        var everything = await Handler(company).Handle(new GetDashboardQuery("HQ"), CancellationToken.None);

        onlyFinanceBank.Value.Tiles.Select(t => t.Code).ToArray().ShouldBe(["cash"]);
        reportingOnly.Value.Tiles.ShouldBeEmpty();
        everything.Value.Tiles.Select(t => t.Code).ToArray().ShouldBe(DashboardTiles.Codes);
    }

    [Fact]
    public void EveryTileNamesTheSourcePermissionOfItsModule() =>
        DashboardTiles.SourcePermissions.Keys.OrderBy(k => k).ToArray().ShouldBe(DashboardTiles.Codes.OrderBy(k => k).ToArray());

    [Fact]
    public async Task AnUnknownCompanyIsNotFound()
    {
        var result = await Handler(null).Handle(new GetDashboardQuery("NOPE"), CancellationToken.None);

        result.Status.ShouldBe(ResultStatus.NotFound);
    }
}
