using System.Globalization;
using System.IO;
using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;
using KaroSmart.Services.Accounting;

namespace KaroSmart.Services.Banking;

/// <summary>
/// Bank statement import, receipt/voucher matching, and period locking.
/// Port of service/finance/BankReconciliationService.java (V2 framework, core loop).
/// Unpresented-cheque/direct-entry/M-Pesa-lag journals remain documented seams.
/// </summary>
public sealed class BankReconciliationService
{
    private static readonly AccountType[] CashAccounts =
    {
        AccountType.CashAtBank, AccountType.BankTuition, AccountType.BankBoarding, AccountType.BankInfrastructure
    };

    private readonly BankStatementRepository _entries;
    private readonly ReconciliationRepository _periods;
    private readonly LedgerRepository _ledger;
    private readonly ReceiptRepository _receipts;
    private readonly DoubleEntryEngine _engine;
    private readonly AuditRepository _audit;

    public BankReconciliationService(BankStatementRepository entries, ReconciliationRepository periods,
        LedgerRepository ledger, ReceiptRepository receipts, DoubleEntryEngine engine, AuditRepository audit)
    {
        _entries = entries;
        _periods = periods;
        _ledger = ledger;
        _receipts = receipts;
        _engine = engine;
        _audit = audit;
    }

    public List<BankStatementEntry> Entries() => _entries.ListAll();

    public int ImportCsv(string path)
    {
        RoleGuard.RequireDataEntry();
        if (!File.Exists(path)) throw new FileNotFoundException("Statement file not found.", path);

        var imported = new List<BankStatementEntry>();
        foreach (var raw in File.ReadLines(path))
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var parts = raw.Split(',');
            if (parts.Length < 5) continue;
            if (parts[0].Trim().Equals("date", StringComparison.OrdinalIgnoreCase)) continue;

            if (!DateOnly.TryParse(parts[0].Trim(), CultureInfo.InvariantCulture, out var date)) continue;
            var direction = parts[3].Trim().Equals("DEBIT", StringComparison.OrdinalIgnoreCase)
                ? StatementDirection.Debit : StatementDirection.Credit;
            if (!decimal.TryParse(parts[4].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount)) continue;

            imported.Add(new BankStatementEntry
            {
                EntryDate = date,
                Description = parts[1].Trim(),
                Reference = parts[2].Trim(),
                Direction = direction,
                Amount = Math.Abs(amount),
                ImportedAt = DateTimeOffset.UtcNow,
                ImportedBy = CurrentSession.Username
            });
        }

        _entries.AddRange(imported);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "STATEMENT_IMPORTED", Detail = $"{imported.Count} rows from {Path.GetFileName(path)}", Category = "BANKING" });
        return imported.Count;
    }

    /// <summary>Match an unmatched credit entry to a receipt with equal amount in the same month.</summary>
    public void MatchToReceipt(long entryId)
    {
        RoleGuard.RequireDataEntry();
        var entry = _entries.ListAll().FirstOrDefault(e => e.Id == entryId)
            ?? throw new InvalidOperationException("Statement entry not found.");
        if (entry.Status == MatchStatus.Matched) return;

        var receipt = _receipts.Recent(20_000).FirstOrDefault(r =>
            r.DirectionAmount() == entry.Amount &&
            r.Date.Year == entry.EntryDate.Year && r.Date.Month == entry.EntryDate.Month);
        if (receipt is null) throw new InvalidOperationException("No receipt matches this amount and month.");

        _entries.MarkMatched(entryId, receipt.ReceiptNumber);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "STATEMENT_MATCHED", Detail = $"{entry.Id} -> {receipt.ReceiptNumber}", Category = "BANKING" });
    }

    public decimal BookBalance()
    {
        var rows = _ledger.Recent(50_000).Where(e => CashAccounts.Contains(e.AccountType));
        return rows.Sum(e => e.Debit - e.Credit);
    }

    public BankReconciliationRecord Lock(string periodLabel, decimal statementBalance, string notes)
    {
        RoleGuard.RequireFinanceAdmin();
        if (string.IsNullOrWhiteSpace(periodLabel)) throw new InvalidOperationException("Period label is required.");

        var book = BookBalance();
        var record = new BankReconciliationRecord
        {
            PeriodLabel = periodLabel,
            StatementBalance = statementBalance,
            BookBalance = book,
            Notes = notes,
            Status = Math.Abs(statementBalance - book) <= 0.01m ? ReconciliationStatus.Locked : ReconciliationStatus.Blocked,
            LockedBy = CurrentSession.Username,
            LockedAt = DateTimeOffset.UtcNow
        };
        _periods.Save(record);
        _audit.Log(new AuditEntry
        {
            Actor = CurrentSession.Username,
            Action = record.Status == ReconciliationStatus.Locked ? "RECONCILIATION_LOCKED" : "RECONCILIATION_BLOCKED",
            Detail = $"{periodLabel} variance {record.Variance:0.00}",
            Category = "BANKING"
        });
        return record;
    }

    public List<BankReconciliationRecord> Reconciliations() => _periods.ListAll();
}

internal static class ReceiptAmountExtensions
{
    public static decimal DirectionAmount(this Receipt receipt) => receipt.Amount;
}
