using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;

namespace KaroSmart.Services.Procurement;

/// <summary>Tender lifecycle Draft -> Published -> Closed -> Evaluated -> Awarded; bids and award record.</summary>
public sealed class TenderService
{
    private readonly TenderRepository _repo;
    private readonly SupplierRepository _suppliers;
    private readonly AuditRepository _audit;

    public TenderService(TenderRepository repo, SupplierRepository suppliers, AuditRepository audit)
    {
        _repo = repo;
        _suppliers = suppliers;
        _audit = audit;
    }

    public List<Tender> ListTenders() => _repo.ListTenders();
    public List<TenderBid> BidsFor(string tenderId) => _repo.ListBids(tenderId);

    public Tender Create(string title, ProcurementCategory category, TenderType type, DateOnly closingOn, string description)
    {
        RoleGuard.RequireDataEntry();
        if (string.IsNullOrWhiteSpace(title)) throw new InvalidOperationException("Tender title is required.");
        var seq = _repo.ListTenders().Count + 1;
        var tender = new Tender
        {
            TenderNumber = $"TN-{DateTime.Now.Year}-{seq:D4}",
            Title = title,
            Category = category,
            Type = type,
            ClosingOn = closingOn,
            Description = description,
            Status = TenderStatus.Draft
        };
        _repo.Save(tender);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "TENDER_CREATED", Detail = tender.TenderNumber, Category = "PROCUREMENT" });
        return tender;
    }

    public void Publish(string tenderId)
    {
        var tender = Find(tenderId);
        if (tender.Status != TenderStatus.Draft) throw new InvalidOperationException("Only draft tenders can be published.");
        tender.Status = TenderStatus.Published;
        tender.PublishedOn = DateOnly.FromDateTime(DateTime.Now);
        _repo.Save(tender);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "TENDER_PUBLISHED", Detail = tender.TenderNumber, Category = "PROCUREMENT" });
    }

    public void Close(string tenderId)
    {
        RoleGuard.RequireFinanceAdmin();
        var tender = Find(tenderId);
        if (tender.Status != TenderStatus.Published) throw new InvalidOperationException("Only published tenders can be closed.");
        tender.Status = TenderStatus.Closed;
        _repo.Save(tender);
    }

    public TenderBid SubmitBid(string tenderId, string supplierId, decimal amount, string notes)
    {
        RoleGuard.RequireDataEntry();
        var tender = Find(tenderId);
        if (tender.Status != TenderStatus.Published) throw new InvalidOperationException("Bids are accepted only while the tender is published.");
        if (amount <= 0m) throw new InvalidOperationException("Bid amount must be greater than zero.");
        var supplier = _suppliers.ListAll().FirstOrDefault(s => s.Id == supplierId)
            ?? throw new InvalidOperationException("Supplier not found.");
        var bid = new TenderBid
        {
            TenderId = tenderId,
            SupplierId = supplierId,
            SupplierName = supplier.Name,
            Amount = amount,
            Notes = notes
        };
        _repo.SaveBid(bid);
        return bid;
    }

    public void EvaluateBid(string bidId, string tenderId, decimal technical, decimal financial)
    {
        RoleGuard.RequireFinanceAdmin();
        var bids = _repo.ListBids(tenderId);
        var bid = bids.FirstOrDefault(b => b.Id == bidId) ?? throw new InvalidOperationException("Bid not found.");
        bid.TechnicalScore = technical;
        bid.FinancialScore = financial;
        bid.Status = BidStatus.Evaluated;
        _repo.SaveBid(bid);
    }

    public TenderAward Award(string tenderId, string bidId)
    {
        RoleGuard.RequireFinanceAdmin();
        var tender = Find(tenderId);
        var bid = _repo.ListBids(tenderId).FirstOrDefault(b => b.Id == bidId)
            ?? throw new InvalidOperationException("Bid not found.");
        bid.Status = BidStatus.Successful;
        _repo.SaveBid(bid);

        var award = new TenderAward
        {
            TenderId = tenderId,
            BidId = bidId,
            SupplierId = bid.SupplierId,
            AwardedAmount = bid.Amount,
            Note = tender.Title
        };
        _repo.SaveAward(award);
        tender.Status = TenderStatus.Awarded;
        _repo.Save(tender);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "TENDER_AWARDED", Detail = $"{tender.TenderNumber} -> {bid.SupplierName}", Category = "PROCUREMENT" });
        return award;
    }

    private Tender Find(string id) =>
        _repo.ListTenders().FirstOrDefault(t => t.Id == id) ??
        throw new InvalidOperationException("Tender not found.");
}
