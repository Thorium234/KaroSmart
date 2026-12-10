using System.Globalization;
using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;
using HesabuDeskPro.Core.Security;
using HesabuDeskPro.Data.Repositories;

namespace HesabuDeskPro.Services.Accounting;

/// <summary>
/// Balanced double-entry posting with a keyed HMAC-SHA256 ledger hash chain.
/// Ported from accounting/DoubleEntryEngine.java.
/// </summary>
public sealed class DoubleEntryEngine
{
    private readonly LedgerRepository _ledger;

    public DoubleEntryEngine(LedgerRepository ledger) => _ledger = ledger;

    public LedgerEntry Post(JournalEntry journal, string actor, TransactionType type = TransactionType.JournalAdjustment)
    {
        if (!journal.IsBalanced)
            throw new InvalidOperationException("Journal lines are not balanced: total debits must equal total credits.");

        var previous = _ledger.LastHash();
        var transactionId = Guid.NewGuid().ToString("N");
        LedgerEntry? first = null;

        foreach (var line in journal.Lines)
        {
            var tx = new FinancialTransaction
            {
                Id = transactionId,
                Date = journal.Date,
                Type = type,
                AccountType = line.Account,
                VoteheadCode = line.VoteheadCode,
                Reference = journal.Reference,
                Description = line.Description,
                Debit = line.Debit,
                Credit = line.Credit,
                CreatedBy = actor
            };

            var entry = new LedgerEntry
            {
                Date = journal.Date,
                AccountType = line.Account,
                VoteheadCode = line.VoteheadCode,
                Reference = journal.Reference,
                Description = line.Description,
                Debit = line.Debit,
                Credit = line.Credit,
                TransactionId = transactionId,
                PreviousHash = previous
            };
            entry.Hash = ComputeHash(entry);
            previous = entry.Hash;
            _ledger.Post(tx, entry);
            first ??= entry;
        }

        return first!;
    }

    public static string ComputeHash(LedgerEntry entry) => IntegrityKey.Sign(BuildPayload(entry));

    public static string BuildPayload(LedgerEntry e) => string.Join("|",
        e.PreviousHash,
        e.AccountType.ToString(),
        e.VoteheadCode,
        e.Reference,
        e.Debit.ToString(CultureInfo.InvariantCulture),
        e.Credit.ToString(CultureInfo.InvariantCulture),
        e.Date.ToString("O"));

    public bool VerifyChain()
    {
        var entries = _ledger.Recent(10_000);
        entries.Reverse();
        var previous = LedgerRepository.GenesisHash;
        foreach (var entry in entries)
        {
            if (entry.PreviousHash != previous) return false;
            if (!IntegrityKey.Verify(BuildPayload(entry), entry.Hash)) return false;
            previous = entry.Hash;
        }
        return true;
    }
}
