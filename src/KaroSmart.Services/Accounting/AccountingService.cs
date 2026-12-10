using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;
using KaroSmart.Services.Accounting;

namespace KaroSmart.Services;

/// <summary>Manual journal entry posting and account balance rollups (port of service/finance/AccountingService.java).</summary>
public sealed class AccountingService
{
    private readonly DoubleEntryEngine _engine;
    private readonly LedgerRepository _ledger;
    private readonly AuditRepository _audit;

    public AccountingService(DoubleEntryEngine engine, LedgerRepository ledger, AuditRepository audit)
    {
        _engine = engine;
        _ledger = ledger;
        _audit = audit;
    }

    public LedgerEntry PostManualJournal(JournalEntry journal)
    {
        RoleGuard.RequireFinanceAdmin();
        if (journal.Lines.Count == 0) throw new InvalidOperationException("Journal has no lines.");
        if (!journal.IsBalanced) throw new InvalidOperationException("Journal is not balanced: debits must equal credits.");
        var posted = _engine.Post(journal, CurrentSession.Username, TransactionType.JournalAdjustment);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "JOURNAL_POSTED", Detail = journal.Reference, Category = "ACCOUNTING" });
        return posted;
    }

    public List<ReportRow> AccountBalances()
    {
        return _ledger.Recent(50_000)
            .GroupBy(e => e.AccountType.ToString())
            .Select(g => new ReportRow
            {
                Account = g.Key,
                Debit = g.Sum(x => x.Debit),
                Credit = g.Sum(x => x.Credit)
            })
            .OrderBy(r => r.Account)
            .ToList();
    }
}
