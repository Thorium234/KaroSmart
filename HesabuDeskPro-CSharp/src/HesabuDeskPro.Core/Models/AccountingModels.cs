using HesabuDeskPro.Core.Enums;

namespace HesabuDeskPro.Core.Models;

public sealed class JournalLine
{
    public AccountType Account { get; set; }
    public string VoteheadCode { get; set; } = "";
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public string Description { get; set; } = "";
}

public sealed class JournalEntry
{
    public DateOnly Date { get; set; }
    public string Reference { get; set; } = "";
    public string Narration { get; set; } = "";
    public List<JournalLine> Lines { get; } = new();

    public decimal TotalDebits => Lines.Sum(l => l.Debit);
    public decimal TotalCredits => Lines.Sum(l => l.Credit);
    public bool IsBalanced => Lines.Count > 0 && TotalDebits == TotalCredits;

    public void AddLine(AccountType account, string voteheadCode, decimal debit, decimal credit, string description)
    {
        Lines.Add(new JournalLine
        {
            Account = account,
            VoteheadCode = voteheadCode,
            Debit = debit,
            Credit = credit,
            Description = description
        });
    }
}

public sealed class FinancialTransaction
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public DateOnly Date { get; set; }
    public TransactionType Type { get; set; }
    public AccountType AccountType { get; set; }
    public string VoteheadCode { get; set; } = "";
    public string Reference { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public string? StudentId { get; set; }
    public string? ReceiptId { get; set; }
    public string? VoucherId { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class LedgerEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public DateOnly Date { get; set; }
    public AccountType AccountType { get; set; }
    public string VoteheadCode { get; set; } = "";
    public string Reference { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public string TransactionId { get; set; } = "";
    public string PreviousHash { get; set; } = "";
    public string Hash { get; set; } = "";
}
