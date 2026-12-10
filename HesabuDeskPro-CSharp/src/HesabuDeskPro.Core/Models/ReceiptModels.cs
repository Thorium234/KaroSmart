using HesabuDeskPro.Core.Enums;

namespace HesabuDeskPro.Core.Models;

public sealed class Receipt
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string ReceiptNumber { get; set; } = "";
    public string StudentId { get; set; } = "";
    public string StudentName { get; set; } = "";
    public DateOnly Date { get; set; }
    public PaymentMode Mode { get; set; }
    public decimal Amount { get; set; }
    public string Reference { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public string? IntegrityHash { get; set; }
    public List<ReceiptLine> Lines { get; } = new();
    public List<FeeAllocation> Allocations { get; } = new();
}

public sealed class ReceiptLine
{
    public string VoteheadCode { get; set; } = "";
    public string VoteheadName { get; set; } = "";
    public decimal OutstandingBefore { get; set; }
    public decimal Applied { get; set; }
    public decimal OutstandingAfter { get; set; }
}
