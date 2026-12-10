using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using KaroSmart.Core.Money;
using KaroSmart.Data.Repositories;
using KaroSmart.Services.Accounting;

namespace KaroSmart.Services.Fees;

/// <summary>
/// Fee structures and annual charge posting. Port of service/fee/FeeCalculationService.java
/// simplified to structure-driven billing with a double-entry AR/income posting.
/// </summary>
public sealed class FeeService
{
    private readonly FeeStructureRepository _structures;
    private readonly StudentLedgerRepository _ledger;
    private readonly StudentRepository _students;
    private readonly DoubleEntryEngine _engine;
    private readonly AuditRepository _audit;

    public FeeService(FeeStructureRepository structures, StudentLedgerRepository ledger,
        StudentRepository students, DoubleEntryEngine engine, AuditRepository audit)
    {
        _structures = structures;
        _ledger = ledger;
        _students = students;
        _engine = engine;
        _audit = audit;
    }

    public List<FeeStructure> ListStructures() => _structures.ListAll();

    public void SaveStructure(FeeStructure structure)
    {
        RoleGuard.RequireDataEntry();
        if (string.IsNullOrWhiteSpace(structure.Name)) throw new InvalidOperationException("Structure name is required.");
        if (structure.Items.Count == 0) throw new InvalidOperationException("Add at least one fee line to the structure.");
        _structures.Save(structure);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "FEE_STRUCTURE_SAVED", Detail = structure.Name, Category = "FEES" });
    }

    public void DeleteStructure(string id)
    {
        RoleGuard.RequireFinanceAdmin();
        _structures.Delete(id);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "FEE_STRUCTURE_DELETED", Detail = id, Category = "FEES" });
    }

    public FeeStructure? MatchStructure(Student student)
    {
        var year = string.IsNullOrWhiteSpace(student.AcademicYear) ? DateTime.Now.Year.ToString() : student.AcademicYear;
        return _structures.ListAll()
            .FirstOrDefault(s => s.AcademicYear == year &&
                (string.IsNullOrWhiteSpace(student.FormClass) || s.Name.Contains(student.FormClass, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>Idempotent annual billing: posts AR debit / income credit once per student.</summary>
    public void ChargeAnnualFees(Student student)
    {
        RoleGuard.RequireDataEntry();
        if (_ledger.HasCharges(student.Id)) return;

        var structure = MatchStructure(student);
        if (structure is null) return;

        foreach (var item in structure.Items)
        {
            var amount = Currency.Money(item.Amount);
            _ledger.UpsertCharge(new StudentFeeLedgerRow
            {
                StudentId = student.Id,
                VoteheadCode = item.VoteheadCode,
                VoteheadName = item.VoteheadName,
                AcademicYear = student.AcademicYear,
                Term = structure.Term.ToString(),
                Charged = amount
            });

            var journal = new JournalEntry
            {
                Date = DateOnly.FromDateTime(DateTime.Now),
                Reference = $"BILL-{student.AdmissionNumber}-ANNUAL",
                Narration = $"Annual fee billing {item.VoteheadName}"
            };
            journal.AddLine(AccountType.AccountsReceivable, item.VoteheadCode, amount, 0m, journal.Narration);
            journal.AddLine(AccountType.TuitionIncome, item.VoteheadCode, 0m, amount, journal.Narration);
            _engine.Post(journal, CurrentSession.Username, TransactionType.FeeCharge);
        }

        student.Charged = Currency.Money(_ledger.TotalCharged(student.Id));
        _students.Upsert(student);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "FEES_CHARGED", Detail = $"{student.AdmissionNumber} from {structure.Name}", Category = "FEES" });
    }

    public List<Student> Arrears() => _students.ListAll().Where(s => s.Arrears > 0m).OrderByDescending(s => s.Arrears).ToList();
}
