using KaroSmart.Core.Enums;

namespace KaroSmart.Core.Models;

public sealed class Supplier
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string ContactPerson { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Address { get; set; } = "";
    public bool Active { get; set; } = true;
}

public sealed class ProcurementRequest
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string RequestNumber { get; set; } = "";
    public string ItemDescription { get; set; } = "";
    public ProcurementCategory Category { get; set; } = ProcurementCategory.Supplies;
    public decimal EstimatedCost { get; set; }
    public string RequestedBy { get; set; } = "";
    public DateOnly RequestDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public ProcurementRequestStatus Status { get; set; } = ProcurementRequestStatus.Draft;
    public string Justification { get; set; } = "";
}

public sealed class ApprovalRecord
{
    public long Id { get; set; }
    public string EntityType { get; set; } = "";
    public string EntityId { get; set; } = "";
    public string Action { get; set; } = "";
    public string Actor { get; set; } = "";
    public string Role { get; set; } = "";
    public DateTimeOffset DecidedAt { get; set; } = DateTimeOffset.UtcNow;
    public string Note { get; set; } = "";
}

public sealed class Tender
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string TenderNumber { get; set; } = "";
    public string Title { get; set; } = "";
    public ProcurementCategory Category { get; set; } = ProcurementCategory.Services;
    public TenderType Type { get; set; } = TenderType.Open;
    public TenderStatus Status { get; set; } = TenderStatus.Draft;
    public DateOnly PublishedOn { get; set; }
    public DateOnly ClosingOn { get; set; }
    public string Description { get; set; } = "";
}

public sealed class TenderBid
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string TenderId { get; set; } = "";
    public string SupplierId { get; set; } = "";
    public string SupplierName { get; set; } = "";
    public decimal Amount { get; set; }
    public DateOnly SubmittedOn { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public decimal TechnicalScore { get; set; }
    public decimal FinancialScore { get; set; }
    public BidStatus Status { get; set; } = BidStatus.Pending;
    public string Notes { get; set; } = "";
}

public sealed class TenderAward
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string TenderId { get; set; } = "";
    public string BidId { get; set; } = "";
    public string SupplierId { get; set; } = "";
    public decimal AwardedAmount { get; set; }
    public DateOnly AwardedOn { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public string Note { get; set; } = "";
}

public sealed class Contract
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string ContractNumber { get; set; } = "";
    public string SupplierId { get; set; } = "";
    public string SupplierName { get; set; } = "";
    public string TenderId { get; set; } = "";
    public string Title { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal Amount { get; set; }
    public ContractStatus Status { get; set; } = ContractStatus.Draft;
    public string SignedBy { get; set; } = "";
    public List<ContractMilestone> Milestones { get; } = new();
}

public sealed class ContractMilestone
{
    public long Id { get; set; }
    public string ContractId { get; set; } = "";
    public string Title { get; set; } = "";
    public DateOnly DueDate { get; set; }
    public decimal Amount { get; set; }
    public bool Done { get; set; }
}
