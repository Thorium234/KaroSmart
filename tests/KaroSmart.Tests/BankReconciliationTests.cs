using System.IO;
using KaroSmart.Core.Enums;
using KaroSmart.Data.Repositories;
using KaroSmart.Services;
using KaroSmart.Services.Accounting;
using KaroSmart.Services.Banking;
using Xunit;

namespace KaroSmart.Tests;

public class BankReconciliationTests : IDisposable
{
    private readonly string _dir;
    private readonly BankStatementRepository _entries = new();
    private readonly ReconciliationRepository _periods = new();
    private readonly LedgerRepository _ledger = new();
    private readonly ReceiptRepository _receipts = new();
    private readonly AuditRepository _audit = new();
    private readonly BankReconciliationService _bank;

    public BankReconciliationTests()
    {
        _dir = TestDb.NewTempDirectory();
        TestDb.Initialize(_dir);
        CurrentSession.SignIn("admin", "Admin", UserRole.Admin);
        _bank = new BankReconciliationService(_entries, _periods, _ledger, _receipts,
            new DoubleEntryEngine(_ledger), _audit);
    }

    [Fact]
    public void CsvImportCreatesRows()
    {
        var path = Path.Combine(_dir, "statement.csv");
        File.WriteAllLines(path, new[]
        {
            "date,description,reference,direction,amount",
            "2026-12-01,School fees,MPESA1,CREDIT,1000",
            "2026-12-02,Bank charge,CHG2,DEBIT,50"
        });

        var count = _bank.ImportCsv(path);
        Assert.Equal(2, count);
        Assert.Equal(2, _bank.Entries().Count);
    }

    [Fact]
    public void ZeroVarianceLocksAndPositiveVarianceBlocks()
    {
        var locked = _bank.Lock("2026-12", 0m, "test");
        Assert.Equal(ReconciliationStatus.Locked, locked.Status);

        var blocked = _bank.Lock("2026-12-retry", 999m, "test");
        Assert.Equal(ReconciliationStatus.Blocked, blocked.Status);
        Assert.Equal(999m, blocked.Variance);
    }

    public void Dispose()
    {
        CurrentSession.SignOut();
        TestDb.Cleanup(_dir);
    }
}
