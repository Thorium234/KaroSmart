using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;
using KaroSmart.Services;
using KaroSmart.Services.Accounting;
using KaroSmart.Services.Fees;
using Xunit;

namespace KaroSmart.Tests;

public class FeeServiceTests : IDisposable
{
    private readonly string _dir;
    private readonly StudentRepository _students = new();
    private readonly FeeStructureRepository _structures = new();
    private readonly StudentLedgerRepository _ledger = new();
    private readonly AuditRepository _audit = new();
    private readonly FeeService _fees;

    public FeeServiceTests()
    {
        _dir = TestDb.NewTempDirectory();
        TestDb.Initialize(_dir);
        CurrentSession.SignIn("admin", "Admin", UserRole.Admin);
        _fees = new FeeService(_structures, _ledger, _students, new DoubleEntryEngine(new LedgerRepository()), _audit);
    }

    [Fact]
    public void AnnualChargeIsIdempotent()
    {
        var structure = new FeeStructure { Name = "Form 1 Fees", AcademicYear = "2026", Term = AcademicTerm.Term1 };
        structure.Items.Add(new FeeStructureItem { VoteheadCode = "TUITION_FEES", VoteheadName = "Tuition", Amount = 12_000m });
        _fees.SaveStructure(structure);

        var student = new Student { AdmissionNumber = "F1-001", FullName = "Ann Doe", FormClass = "Form 1", AcademicYear = "2026" };
        _students.Upsert(student);

        _fees.ChargeAnnualFees(student);
        _fees.ChargeAnnualFees(student);

        var rows = _ledger.ListByStudent(student.Id);
        Assert.Single(rows);
        Assert.Equal(12_000m, rows.Sum(r => r.Charged));
    }

    [Fact]
    public void StructureWithoutItemsIsRejected()
    {
        var empty = new FeeStructure { Name = "Broken", AcademicYear = "2026" };
        Assert.Throws<InvalidOperationException>(() => _fees.SaveStructure(empty));
    }

    public void Dispose()
    {
        CurrentSession.SignOut();
        TestDb.Cleanup(_dir);
    }
}
