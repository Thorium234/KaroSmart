using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;
using HesabuDeskPro.Core.Money;
using HesabuDeskPro.Core.Security;
using HesabuDeskPro.Data.Repositories;
using HesabuDeskPro.Services.Accounting;

namespace HesabuDeskPro.Services;

public sealed class ReceiptService
{
    private readonly ReceiptRepository _receipts;
    private readonly StudentRepository _students;
    private readonly DoubleEntryEngine _engine;
    private readonly AuditRepository _audit;

    public ReceiptService(ReceiptRepository receipts, StudentRepository students,
        DoubleEntryEngine engine, AuditRepository audit)
    {
        _receipts = receipts;
        _students = students;
        _engine = engine;
        _audit = audit;
    }

    public Receipt Capture(string studentId, PaymentMode mode, decimal amount, string reference, string actor)
    {
        RoleGuard.RequireReceiptCreation();
        if (amount <= 0m) throw new InvalidOperationException("Receipt amount must be positive.");

        var student = _students.FindById(studentId) ?? throw new InvalidOperationException("Student not found.");
        var dues = new List<FeeDue>
        {
            new("ARREARS", "Outstanding school fees", student.Arrears)
        };
        var allocation = ReceiptAllocationEngine.Allocate(dues, student.Advance, Currency.Money(amount));

        var receipt = new Receipt
        {
            ReceiptNumber = _receipts.NextNumber(),
            StudentId = student.Id,
            StudentName = student.FullName,
            Date = DateOnly.FromDateTime(DateTime.Now),
            Mode = mode,
            Amount = Currency.Money(amount),
            Reference = reference.Trim(),
            CreatedBy = actor
        };

        foreach (var a in allocation.Allocations)
        {
            receipt.Allocations.Add(a);
            receipt.Lines.Add(new ReceiptLine
            {
                VoteheadCode = a.Code,
                VoteheadName = a.Name,
                OutstandingBefore = student.Arrears,
                Applied = a.Applied,
                OutstandingAfter = Currency.Money(Math.Max(0m, student.Arrears - a.Applied))
            });
        }

        var payload = string.Join("|", receipt.ReceiptNumber, receipt.StudentId, receipt.Date.ToString("O"),
            receipt.Amount.ToString(CultureInfo.InvariantCulture), receipt.Mode, receipt.Reference);
        receipt.IntegrityHash = IntegrityKey.Sign(payload);

        _receipts.Save(receipt);

        var journal = new JournalEntry
        {
            Date = receipt.Date,
            Reference = receipt.ReceiptNumber,
            Narration = $"Fees received from {student.FullName}"
        };
        journal.AddLine(AccountType.BankTuition, "BANK_TUITION", receipt.Amount, 0m, receipt.ReceiptNumber);
        journal.AddLine(AccountType.AccountsReceivable, "ARREARS", 0m, receipt.Amount, receipt.ReceiptNumber);
        _engine.Post(journal, actor, TransactionType.FeeReceipt);

        student.Paid = Currency.Money(student.Paid + allocation.AppliedToDues);
        student.Advance = allocation.RemainingAdvance;
        _students.UpdateBalance(student.Id, student.Charged, student.Paid, student.Advance);

        _audit.Log(new AuditEntry
        {
            Actor = actor,
            Action = "RECEIPT_POSTED",
            Detail = $"{receipt.ReceiptNumber} for {student.FullName} ({Currency.Format(receipt.Amount)})",
            Category = "ACCOUNTING"
        });

        return receipt;
    }

    public List<Receipt> Recent(int limit = 100) => _receipts.Recent(limit);
}
