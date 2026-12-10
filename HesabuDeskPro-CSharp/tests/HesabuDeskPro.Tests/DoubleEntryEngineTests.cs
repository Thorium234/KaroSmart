using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;
using HesabuDeskPro.Core.Security;
using HesabuDeskPro.Data.Repositories;
using HesabuDeskPro.Services.Accounting;
using Xunit;

namespace HesabuDeskPro.Tests;

public class DoubleEntryEngineTests : IDisposable
{
    private readonly string _dir;
    private readonly LedgerRepository _ledger;
    private readonly DoubleEntryEngine _engine;

    public DoubleEntryEngineTests()
    {
        _dir = TestDb.NewTempDirectory();
        TestDb.Initialize(_dir);
        _ledger = new LedgerRepository();
        _engine = new DoubleEntryEngine(_ledger);
    }

    [Fact]
    public void UnbalancedJournalIsRejected()
    {
        var journal = new JournalEntry { Date = DateOnly.FromDateTime(DateTime.Now), Reference = "T1" };
        journal.AddLine(AccountType.CashAtBank, "BANK", 100m, 0m, "debit side only");
        journal.AddLine(AccountType.TuitionIncome, "TUITION", 0m, 90m, "credit 90");

        Assert.Throws<InvalidOperationException>(() => _engine.Post(journal, "tester"));
        Assert.Empty(_ledger.Recent(100));
    }

    [Fact]
    public void BalancedPostProducesLinkedHashChain()
    {
        var j1 = new JournalEntry { Date = DateOnly.FromDateTime(DateTime.Now), Reference = "R1" };
        j1.AddLine(AccountType.CashAtBank, "BANK", 500m, 0m, "cash receipt");
        j1.AddLine(AccountType.AccountsReceivable, "ARREARS", 0m, 500m, "reduce arrears");
        _engine.Post(j1, "tester", TransactionType.FeeReceipt);

        var j2 = new JournalEntry { Date = DateOnly.FromDateTime(DateTime.Now), Reference = "V1" };
        j2.AddLine(AccountType.SalariesExpense, "SALARIES", 120m, 0m, "salary");
        j2.AddLine(AccountType.CashAtBank, "BANK", 0m, 120m, "pay cash");
        _engine.Post(j2, "tester", TransactionType.PayrollPost);

        Assert.True(_engine.VerifyChain());
        Assert.Equal(4, _ledger.Recent(100).Count);
    }

    [Fact]
    public void TamperedHashDoesNotVerify()
    {
        var journal = new JournalEntry { Date = DateOnly.FromDateTime(DateTime.Now), Reference = "T2" };
        journal.AddLine(AccountType.CashAtBank, "BANK", 10m, 0m, "x");
        journal.AddLine(AccountType.TuitionIncome, "TUITION", 0m, 10m, "y");
        _engine.Post(journal, "tester");

        var entry = Assert.Single(_ledger.Recent(1));
        var payload = DoubleEntryEngine.BuildPayload(entry);
        Assert.False(IntegrityKey.Verify(payload, entry.Hash + "00"));
    }

    public void Dispose() => TestDb.Cleanup(_dir);
}
