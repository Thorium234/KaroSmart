using KaroSmart.Core.Enums;

namespace KaroSmart.Core.Models;

public sealed class Creditor
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Description { get; set; } = "";
    public string Email { get; set; } = "";
    public string Address { get; set; } = "";
}

public sealed class Commitment
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string CreditorId { get; set; } = "";
    public string VoteheadCode { get; set; } = "";
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public string Description { get; set; } = "";
}

public sealed class PaymentVoucher
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Number { get; set; } = "";
    public string Payee { get; set; } = "";
    public string VoteheadCode { get; set; } = "";
    public decimal Amount { get; set; }
    public VoucherStatus Status { get; set; } = VoucherStatus.Draft;
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public string Description { get; set; } = "";
    public string? ApprovedBy { get; set; }
    public string? PostedBy { get; set; }
}

public sealed class Lpo
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Number { get; set; } = "";
    public string SupplierId { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public DateOnly IssueDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public string Status { get; set; } = "Draft"; // Draft, Issued, Received, Closed
}

public sealed class Invoice
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Number { get; set; } = "";
    public string CreditorId { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public string Status { get; set; } = "Unpaid"; // Unpaid, PartlyPaid, Paid, Disputed
}

public sealed class Imprest
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string StaffName { get; set; } = "";
    public string Purpose { get; set; } = "";
    public decimal Amount { get; set; }
    public DateOnly AdvancedOn { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public decimal Surrendered { get; set; }
    public string Status { get; set; } = "Outstanding"; // Outstanding, Surrendered, Closed
}
