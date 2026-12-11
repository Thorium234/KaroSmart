using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;

namespace KaroSmart.Services.Procurement;

public sealed class ContractService
{
    private readonly ContractRepository _repo;
    private readonly TenderRepository _tenders;
    private readonly AuditRepository _audit;

    public ContractService(ContractRepository repo, TenderRepository tenders, AuditRepository audit)
    {
        _repo = repo;
        _tenders = tenders;
        _audit = audit;
    }

    public List<Contract> List() => _repo.ListAll();

    public Contract CreateFromAward(TenderAward award, string title, DateOnly start, DateOnly end, decimal amount)
    {
        RoleGuard.RequireFinanceAdmin();
        var seq = _repo.ListAll().Count + 1;
        var supplierName = _tenders.ListBids(award.TenderId).FirstOrDefault(b => b.Id == award.BidId)?.SupplierName ?? "";
        var contract = new Contract
        {
            ContractNumber = $"CT-{DateTime.Now.Year}-{seq:D4}",
            SupplierId = award.SupplierId,
            SupplierName = supplierName,
            TenderId = award.TenderId,
            Title = title,
            StartDate = start,
            EndDate = end,
            Amount = amount > 0m ? amount : award.AwardedAmount,
            Status = ContractStatus.Draft,
            SignedBy = CurrentSession.Username
        };
        _repo.Save(contract);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "CONTRACT_CREATED", Detail = contract.ContractNumber, Category = "PROCUREMENT" });
        return contract;
    }

    public void Activate(string contractId)
    {
        var contract = Find(contractId);
        if (contract.Status != ContractStatus.Draft) throw new InvalidOperationException("Only draft contracts can be activated.");
        contract.Status = ContractStatus.Active;
        _repo.Save(contract);
    }

    public void Complete(string contractId)
    {
        RoleGuard.RequireFinanceAdmin();
        var contract = Find(contractId);
        if (contract.Status != ContractStatus.Active) throw new InvalidOperationException("Only active contracts can be completed.");
        contract.Status = ContractStatus.Completed;
        _repo.Save(contract);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "CONTRACT_COMPLETED", Detail = contract.ContractNumber, Category = "PROCUREMENT" });
    }

    private Contract Find(string id) =>
        _repo.ListAll().FirstOrDefault(c => c.Id == id) ??
        throw new InvalidOperationException("Contract not found.");
}
