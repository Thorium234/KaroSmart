using KaroSmart.Core.Enums;
using KaroSmart.Core.Money;

namespace KaroSmart.Core.Models;

public sealed class Votehead
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public AccountType Account { get; set; } = AccountType.CashAtBank;
}

public sealed class FeeStructure
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string AcademicYear { get; set; } = "";
    public AcademicTerm Term { get; set; }
    public List<FeeStructureItem> Items { get; } = new();
}

public sealed class FeeStructureItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string VoteheadCode { get; set; } = "";
    public string VoteheadName { get; set; } = "";
    public decimal Amount { get; set; }
    public string TargetTerm { get; set; } = "";
}

public sealed class FeeAllocation
{
    public string Code { get; }
    public string Name { get; }
    public decimal Due { get; }
    public decimal Applied { get; }

    public FeeAllocation(string code, string name, decimal due, decimal applied)
    {
        Code = code;
        Name = name;
        Due = Currency.Money(due);
        Applied = Currency.Money(applied);
    }
}

/// <summary>Per-student, per-votehead fee ledger row (port of model/student/StudentFeeLedger.java).</summary>
public sealed class StudentFeeLedgerRow
{
    public long Id { get; set; }
    public string StudentId { get; set; } = "";
    public string VoteheadCode { get; set; } = "";
    public string VoteheadName { get; set; } = "";
    public string AcademicYear { get; set; } = "";
    public string Term { get; set; } = "";
    public decimal Charged { get; set; }
    public decimal Paid { get; set; }
    public decimal Outstanding => Currency.Money(Charged - Paid);
}

public sealed class StudentTermBalance
{
    public string StudentId { get; set; } = "";
    public string AcademicYear { get; set; } = "";
    public string Term { get; set; } = "";
    public decimal Charged { get; set; }
    public decimal Paid { get; set; }
    public decimal Advance { get; set; }
}
