using KaroSmart.Core.Enums;

namespace KaroSmart.Core.Models;

public sealed class BankStatementEntry
{
    public long Id { get; set; }
    public DateOnly EntryDate { get; set; }
    public string Description { get; set; } = "";
    public string Reference { get; set; } = "";
    public StatementDirection Direction { get; set; }
    public decimal Amount { get; set; }
    public MatchStatus Status { get; set; } = MatchStatus.Unmatched;
    public string MatchRef { get; set; } = "";
    public DateTimeOffset ImportedAt { get; set; } = DateTimeOffset.UtcNow;
    public string ImportedBy { get; set; } = "";
}

public sealed class BankReconciliationRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string PeriodLabel { get; set; } = "";
    public decimal StatementBalance { get; set; }
    public decimal BookBalance { get; set; }
    public decimal Variance => StatementBalance - BookBalance;
    public ReconciliationStatus Status { get; set; } = ReconciliationStatus.Draft;
    public string? LockedBy { get; set; }
    public DateTimeOffset? LockedAt { get; set; }
    public string Notes { get; set; } = "";
}
