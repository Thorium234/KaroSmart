using HesabuDeskPro.Core.Enums;

namespace HesabuDeskPro.Core.Models;

public sealed class Creditor
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Description { get; set; } = "";
}

public sealed class Commitment
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string CreditorId { get; set; } = "";
    public string VoteheadCode { get; set; } = "";
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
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
    public DateOnly Date { get; set; }
    public string Description { get; set; } = "";
    public string? ApprovedBy { get; set; }
    public string? PostedBy { get; set; }
}

public sealed class Lpo { public string Id { get; set; } = Guid.NewGuid().ToString("N"); public string Number { get; set; } = ""; public decimal Amount { get; set; } }
public sealed class Invoice { public string Id { get; set; } = Guid.NewGuid().ToString("N"); public string Number { get; set; } = ""; public decimal Amount { get; set; } }
public sealed class Imprest { public string Id { get; set; } = Guid.NewGuid().ToString("N"); public string StaffName { get; set; } = ""; public decimal Amount { get; set; } public decimal Surrendered { get; set; } }
