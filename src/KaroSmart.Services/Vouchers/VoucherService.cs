using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;
using KaroSmart.Services.Accounting;
using KaroSmart.Services.Budget;

namespace KaroSmart.Services.Vouchers;

/// <summary>
/// Creditors, commitments, and the payment-voucher approval/posting workflow:
/// Draft -> PendingApproval -> Approved -> Posted (or Rejected).
/// Port of service/voucher/PaymentVoucherService.java with explicit role gates (review fix H2).
/// </summary>
public sealed class VoucherService
{
    private readonly VoucherRepository _repo;
    private readonly DoubleEntryEngine _engine;
    private readonly BudgetService _budget;
    private readonly AuditRepository _audit;

    public VoucherService(VoucherRepository repo, DoubleEntryEngine engine, BudgetService budget, AuditRepository audit)
    {
        _repo = repo;
        _engine = engine;
        _budget = budget;
        _audit = audit;
    }

    public List<Creditor> Creditors() => _repo.ListCreditors();

    public Creditor AddCreditor(string name, string phone, string description, string email, string address)
    {
        RoleGuard.RequireDataEntry();
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Creditor name is required.");
        var creditor = new Creditor { Name = name.Trim(), Phone = phone, Description = description, Email = email, Address = address };
        _repo.UpsertCreditor(creditor);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "CREDITOR_CREATED", Detail = name, Category = "VOUCHERS" });
        return creditor;
    }

    public List<Commitment> Commitments() => _repo.ListCommitments();

    public void CreateCommitment(string creditorId, string voteheadCode, decimal amount, string description)
    {
        RoleGuard.RequireDataEntry();
        if (string.IsNullOrWhiteSpace(creditorId)) throw new InvalidOperationException("Select a creditor.");
        if (string.IsNullOrWhiteSpace(voteheadCode)) throw new InvalidOperationException("Select a votehead.");
        if (amount <= 0m) throw new InvalidOperationException("Amount must be greater than zero.");
        _repo.AddCommitment(new Commitment
        {
            CreditorId = creditorId,
            VoteheadCode = voteheadCode,
            Amount = amount,
            Description = description
        });
    }

    public List<PaymentVoucher> Vouchers() => _repo.ListVouchers();

    public PaymentVoucher CreateVoucher(string payee, string voteheadCode, decimal amount, string description)
    {
        RoleGuard.RequireDataEntry();
        if (string.IsNullOrWhiteSpace(payee)) throw new InvalidOperationException("Payee is required.");
        if (amount <= 0m) throw new InvalidOperationException("Voucher amount must be greater than zero.");
        var voucher = new PaymentVoucher
        {
            Number = _repo.NextVoucherNumber(),
            Payee = payee.Trim(),
            VoteheadCode = voteheadCode,
            Amount = amount,
            Description = description,
            Status = VoucherStatus.Draft,
            Date = DateOnly.FromDateTime(DateTime.Now)
        };
        _repo.SaveVoucher(voucher);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "VOUCHER_DRAFTED", Detail = voucher.Number, Category = "VOUCHERS" });
        return voucher;
    }

    public void Submit(string voucherId)
    {
        var voucher = Find(voucherId);
        if (voucher.Status != VoucherStatus.Draft) throw new InvalidOperationException("Only drafts can be submitted.");
        voucher.Status = VoucherStatus.PendingApproval;
        _repo.SaveVoucher(voucher);
    }

    public void Approve(string voucherId)
    {
        RoleGuard.RequireFinanceAdmin();
        var voucher = Find(voucherId);
        if (voucher.Status != VoucherStatus.PendingApproval)
            throw new InvalidOperationException("Only pending vouchers can be approved.");
        voucher.Status = VoucherStatus.Approved;
        voucher.ApprovedBy = CurrentSession.Username;
        _repo.SaveVoucher(voucher);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "VOUCHER_APPROVED", Detail = voucher.Number, Category = "VOUCHERS" });
    }

    public void Reject(string voucherId)
    {
        RoleGuard.RequireFinanceAdmin();
        var voucher = Find(voucherId);
        if (voucher.Status is VoucherStatus.Posted or VoucherStatus.Reversed)
            throw new InvalidOperationException("Posted vouchers cannot be rejected.");
        voucher.Status = VoucherStatus.Rejected;
        _repo.SaveVoucher(voucher);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "VOUCHER_REJECTED", Detail = voucher.Number, Category = "VOUCHERS" });
    }

    public void Post(string voucherId)
    {
        RoleGuard.RequireFinanceAdmin();
        var voucher = Find(voucherId);
        if (voucher.Status != VoucherStatus.Approved)
            throw new InvalidOperationException("Voucher must be approved before posting.");

        var period = DateTime.Now.ToString("yyyy-MM");
        if (_budget.IsOverBudget(voucher.VoteheadCode, period))
            throw new InvalidOperationException($"Votehead {voucher.VoteheadCode} is over budget for {period}; adjust the budget before posting.");

        var journal = new JournalEntry
        {
            Date = voucher.Date,
            Reference = voucher.Number,
            Narration = voucher.Description
        };
        journal.AddLine(ExpenseAccount(voucher.VoteheadCode), voucher.VoteheadCode, voucher.Amount, 0m, voucher.Description);
        journal.AddLine(AccountType.CashAtBank, "BANK", 0m, voucher.Amount, voucher.Description);
        _engine.Post(journal, CurrentSession.Username, TransactionType.PaymentVoucher);
        _budget.RecordActual(voucher.VoteheadCode, period, voucher.Amount);

        voucher.Status = VoucherStatus.Posted;
        voucher.PostedBy = CurrentSession.Username;
        _repo.SaveVoucher(voucher);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "VOUCHER_POSTED", Detail = $"{voucher.Number} {voucher.Amount:0.00}", Category = "VOUCHERS" });
    }

    private static AccountType ExpenseAccount(string voteheadCode) => voteheadCode switch
    {
        "SALARIES" => AccountType.SalariesExpense,
        "TL_MATERIALS" => AccountType.TeachingLearningMaterials,
        "INFRA_EXPANSION" => AccountType.InfrastructureExpansion,
        _ => AccountType.SalariesExpense
    };

    private PaymentVoucher Find(string id) =>
        _repo.ListVouchers().FirstOrDefault(v => v.Id == id) ??
        throw new InvalidOperationException("Voucher not found.");
}
