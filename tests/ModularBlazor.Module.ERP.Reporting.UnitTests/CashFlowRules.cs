using ModularBlazor.Module.ERP.Reporting.Core.CashAggregate;
using ModularBlazor.Module.ERP.Reporting.UseCases.Cash;

namespace ModularBlazor.Module.ERP.Reporting.UnitTests;

/// <summary>The cash flow forecast's figures from rows in memory: buckets, overdue, running balance, credit notes, settlements, payroll and what is left out.</summary>
public sealed class CashFlowRules
{
    // A Tuesday. The 13 weeks run 2027-06-15 to 2027-09-13 (91 days); the month ends inside are 30 June, 31 July and 31 August.
    private static readonly DateOnly AsOf = new(2027, 6, 15);
    private static readonly DateTimeOffset Now = new(2027, 6, 15, 9, 0, 0, TimeSpan.Zero);

    private static BankAccountCopy Bank(string code, string ledger, bool active = true) => BankAccountCopy.Create("HQ", code, code, code, ledger, active, 1);

    private static LedgerBalance Ledger(string account, decimal debit, decimal credit) => LedgerBalance.Create("HQ", account, debit, credit);

    private static OpenItemRow Item(string kind, string number, DateOnly due, decimal gross, string currency = "EGP", string? original = null) =>
        OpenItemRow.Create("HQ", kind, number, "P1", "Party", "طرف", due, gross, currency, original);

    private static SettlementRow Paid(string side, string treasury, string document, decimal amount) => SettlementRow.Create("HQ", treasury, side, document, amount);

    private static PayrollRunCopy Run(string id, DateOnly date, decimal net, string currency = "EGP", int attempt = 1) => PayrollRunCopy.Create("HQ", id, date, net, currency, attempt);

    private static CashFlowDto Build(
        IEnumerable<OpenItemRow>? items = null, IEnumerable<SettlementRow>? paid = null, IEnumerable<PayrollRunCopy>? runs = null, decimal opening = 0m, DateOnly? asOf = null) =>
        CashFlowForecast.Build("HQ", "EGP", asOf ?? AsOf, Now, [Bank("B1", "1101")], opening == 0m ? [] : [Ledger("1101", opening, 0m)], items ?? [], paid ?? [], runs ?? []);

    [Fact]
    public void TheOpeningBalanceIsDebitLessCreditOfTheLedgerAccountsOfActiveBanksEachOnce()
    {
        var (balance, accounts) = CashFlowForecast.OpeningBalance(
            [Bank("B1", "1101"), Bank("B2", "1102"), Bank("OLD", "1103", active: false), Bank("B3", "1101")],
            [Ledger("1101", 1000m, 250m), Ledger("1102", 100m, 400m), Ledger("1103", 9999m, 0m), Ledger("5000", 77m, 0m)]);

        (balance, accounts).ShouldBe((450m, 2));
    }

    [Fact]
    public void ThirteenWeeksOfSevenDaysStartAtTheAsOfDate()
    {
        var f = Build();

        f.Weeks.Count.ShouldBe(13);
        f.Weeks[0].From.ShouldBe(AsOf);
        f.Weeks[0].To.ShouldBe(AsOf.AddDays(6));
        f.Weeks[1].From.ShouldBe(AsOf.AddDays(7));
        f.Weeks[12].To.ShouldBe(AsOf.AddDays(90));
        f.HorizonEnd.ShouldBe(AsOf.AddDays(90));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(6, 1)]
    [InlineData(7, 2)]
    [InlineData(90, 13)]
    public void AnInvoiceFallsInTheWeekOfItsDueDate(int daysAfter, int week)
    {
        var f = Build([Item("invoice", "INV-1", AsOf.AddDays(daysAfter), 100m)]);

        f.Weeks.Where(w => w.Receipts != 0m).Select(w => (w.Number, w.Receipts)).ShouldBe([(week, 100m)]);
        f.LaterDocuments.ShouldBe(0);
    }

    [Fact]
    public void WhatIsDueAfterTheLastWeekIsCountedAndKeptOutOfTheTable()
    {
        var f = Build([Item("invoice", "INV-1", AsOf.AddDays(91), 100m), Item("bill", "BILL-1", AsOf.AddDays(200), 40m)]);

        f.Totals.Receipts.ShouldBe(0m);
        (f.LaterDocuments, f.LaterReceipts, f.LaterPayments).ShouldBe((2, 100m, 40m));
    }

    [Fact]
    public void OverdueItemsAreShownOnTheirOwnAndCountedInWeekOne()
    {
        var f = Build([Item("invoice", "INV-1", AsOf.AddDays(-1), 300m), Item("invoice", "INV-2", AsOf.AddDays(3), 50m), Item("bill", "BILL-1", AsOf.AddDays(-20), 120m)]);

        (f.Overdue.Receipts, f.Overdue.Payments, f.Overdue.ReceiptDocuments, f.Overdue.PaymentDocuments).ShouldBe((300m, 120m, 1, 1));
        (f.Weeks[0].Receipts, f.Weeks[0].Payments, f.Weeks[0].Net).ShouldBe((350m, 120m, 230m));
        f.Totals.Receipts.ShouldBe(350m); // the overdue row is not added again
    }

    [Fact]
    public void TheBalanceRunsOnWeekByWeekAndTheLowestIsFlaggedWhenNegative()
    {
        var f = Build([Item("invoice", "INV-1", AsOf, 500m), Item("bill", "BILL-1", AsOf.AddDays(8), 2000m), Item("invoice", "INV-2", AsOf.AddDays(30), 1000m)], opening: 1000m);

        f.OpeningBalance.ShouldBe(1000m);
        f.Weeks.Take(3).Select(w => w.ClosingBalance).ShouldBe([1500m, -500m, -500m]);
        (f.LowestBalance, f.LowestWeek, f.LowestIsNegative).ShouldBe((-500m, 2, true)); // the first week of equals
        f.Weeks[12].ClosingBalance.ShouldBe(500m);
        (f.Totals.Net, f.Totals.ClosingBalance).ShouldBe((-500m, 500m));
    }

    [Fact]
    public void ABalanceThatStaysAboveZeroIsNotFlagged()
    {
        var f = Build([Item("invoice", "INV-1", AsOf.AddDays(1), 10m)], opening: 5m);

        (f.LowestBalance, f.LowestWeek, f.LowestIsNegative).ShouldBe((15m, 1, false));
    }

    [Fact]
    public void ACreditNoteTakesFromItsOriginalWhateverOrderTheyAreHeldIn()
    {
        var invoice = Item("invoice", "INV-1", AsOf.AddDays(10), 1000m);
        var note = Item("credit-note", "CN-1", AsOf.AddDays(2), 300m, original: "INV-1");

        foreach (var items in new[] { new[] { invoice, note }, [note, invoice] })
        {
            var f = Build(items);
            f.Weeks[1].Receipts.ShouldBe(700m);
            f.Weeks[0].Receipts.ShouldBe(0m); // the note does not stand on its own date
            f.Totals.Receipts.ShouldBe(700m);
        }
    }

    [Fact]
    public void ADebitNoteReducesABillAndACreditNoteWithAnUnknownOriginalIsNegativeOnItsOwnDate()
    {
        var f = Build(
        [
            Item("bill", "BILL-1", AsOf.AddDays(14), 400m), Item("debit-note", "DN-1", AsOf.AddDays(1), 100m, original: "BILL-1"),
            Item("credit-note", "CN-9", AsOf.AddDays(21), 60m, original: "INV-GONE")
        ]);

        f.Weeks[2].Payments.ShouldBe(300m);
        f.Weeks[3].Receipts.ShouldBe(-60m);
    }

    [Fact]
    public void ASalesNoteDoesNotTakeFromAPurchaseDocumentOfTheSameNumber()
    {
        var f = Build([Item("bill", "X-1", AsOf.AddDays(1), 400m), Item("credit-note", "CN-1", AsOf.AddDays(1), 50m, original: "X-1")]);

        f.Weeks[0].Payments.ShouldBe(400m);
        f.Weeks[0].Receipts.ShouldBe(-50m);
    }

    [Fact]
    public void WhatAReceiptSettledLeavesOnlyTheRestAndAFullySettledDocumentIsGone()
    {
        var f = Build(
            [Item("invoice", "INV-1", AsOf.AddDays(3), 1000m), Item("invoice", "INV-2", AsOf.AddDays(3), 200m), Item("bill", "INV-1", AsOf.AddDays(3), 80m)],
            [Paid("sales", "RC-1", "INV-1", 250m), Paid("sales", "RC-2", "INV-1", 150m), Paid("sales", "RC-3", "INV-2", 200m)]);

        (f.Weeks[0].Receipts, f.Weeks[0].Payments).ShouldBe((600m, 80m)); // a receipt does not settle a bill that happens to share the number
    }

    [Fact]
    public void AnOverpaidDocumentLeavesNothingNotANegativeAmount()
    {
        var f = Build([Item("invoice", "INV-1", AsOf.AddDays(3), 100m)], [Paid("sales", "RC-1", "INV-1", 130m)]);

        f.Totals.Receipts.ShouldBe(0m);
    }

    [Fact]
    public void DocumentsInOtherCurrenciesAreLeftOutAndCountedOnce()
    {
        var f = Build(
        [
            Item("invoice", "INV-1", AsOf.AddDays(3), 100m), Item("invoice", "INV-2", AsOf.AddDays(3), 70m, "USD"), Item("bill", "BILL-1", AsOf.AddDays(3), 9m, "EUR"),
            Item("credit-note", "CN-1", AsOf.AddDays(3), 5m, "USD", original: "NOPE"), Item("invoice", "INV-3", AsOf.AddDays(3), 40m, "USD")
        ],
            [Paid("sales", "RC-1", "INV-3", 40m)]);

        f.Totals.Receipts.ShouldBe(100m);
        f.Totals.Payments.ShouldBe(0m);
        f.OtherCurrencyDocuments.ShouldBe(3); // INV-2, BILL-1 and the unmatched note; INV-3 is settled, so nothing is left of it to leave out
    }

    [Fact]
    public void APayrollRunInTheHorizonIsAPaymentOnItsDate()
    {
        var f = Build(runs: [Run("HQ-2027-06", new DateOnly(2027, 6, 30), 900m), Run("HQ-2027-07", new DateOnly(2027, 7, 31), 950m), Run("HQ-2027-08", new DateOnly(2027, 8, 31), 970m)]);

        f.Weeks.Where(w => w.Payroll != 0m).Select(w => (w.Number, w.Payroll, w.PayrollProjected)).ShouldBe([(3, 900m, false), (7, 950m, false), (12, 970m, false)]);
        f.ProjectedPayrollMonths.ShouldBe(0);
        f.Totals.Net.ShouldBe(-2820m);
    }

    [Fact]
    public void AMonthEndWithNoRunYetGetsTheLatestRunsNetAndIsMarkedProjected()
    {
        var f = Build(runs: [Run("HQ-2027-05", new DateOnly(2027, 5, 31), 800m), Run("HQ-2027-06", new DateOnly(2027, 6, 30), 900m)]);

        // June is known (900, not projected); July and August are projected from the latest run (June).
        f.Weeks.Where(w => w.Payroll != 0m).Select(w => (w.Number, w.Payroll, w.PayrollProjected)).ShouldBe([(3, 900m, false), (7, 900m, true), (12, 900m, true)]);
        (f.ProjectedPayrollMonths, f.ProjectedPayrollAmount, f.ProjectedFromRun).ShouldBe((2, 900m, "HQ-2027-06"));
    }

    [Fact]
    public void ARunDatedInThePastIsNotForecastButStillGivesTheProjection()
    {
        var f = Build(runs: [Run("HQ-2027-05", new DateOnly(2027, 5, 31), 800m)]);

        f.Weeks.Where(w => w.Payroll != 0m).Select(w => (w.Number, w.Payroll, w.PayrollProjected)).ShouldBe([(3, 800m, true), (7, 800m, true), (12, 800m, true)]);
        f.ProjectedPayrollMonths.ShouldBe(3);
    }

    [Fact]
    public void WithNoRunKnownNothingIsProjected()
    {
        var f = Build();

        f.Totals.Payroll.ShouldBe(0m);
        (f.ProjectedPayrollMonths, f.ProjectedFromRun).ShouldBe((0, null));
    }

    [Fact]
    public void ARunInAnotherCurrencyIsLeftOutAndCounted()
    {
        var f = Build(runs: [Run("HQ-2027-06", new DateOnly(2027, 6, 30), 900m, "USD")]);

        f.Totals.Payroll.ShouldBe(0m);
        (f.OtherCurrencyPayrollRuns, f.ProjectedPayrollMonths).ShouldBe((1, 0));
    }

    [Fact]
    public void AMonthEndOnTheAsOfDateCounts()
    {
        var f = Build(runs: [Run("HQ-2027-05", new DateOnly(2027, 5, 31), 100m)], asOf: new DateOnly(2027, 6, 30));

        f.Weeks[0].Payroll.ShouldBe(100m); // 30 June is the as-of date itself
        f.Weeks[0].PayrollProjected.ShouldBeTrue();
    }

    [Fact]
    public void FiguresAreRoundedToTwoDecimalsAndNeverNegativeZero()
    {
        CashFlowForecast.Clean(-0.001m).ToString(System.Globalization.CultureInfo.InvariantCulture).ShouldBe("0");
        CashFlowForecast.Clean(10.005m).ShouldBe(10.01m);
        var f = Build([Item("invoice", "INV-1", AsOf.AddDays(1), 10.005m), Item("bill", "BILL-1", AsOf.AddDays(1), 10.005m)]);

        f.Weeks[0].Net.ToString(System.Globalization.CultureInfo.InvariantCulture).ShouldBe("0");
        f.Weeks[0].ClosingBalance.ToString(System.Globalization.CultureInfo.InvariantCulture).ShouldBe("0");
    }

    [Theory]
    [InlineData(-30, true)]
    [InlineData(30, true)]
    [InlineData(-31, false)]
    [InlineData(31, false)]
    public void TheAsOfDateMayBeAtMostThirtyDaysFromToday(int days, bool allowed) =>
        (CashFlowForecast.CheckAsOf(new DateOnly(2027, 6, 15).AddDays(days), new DateOnly(2027, 6, 15)) is null).ShouldBe(allowed);
}
