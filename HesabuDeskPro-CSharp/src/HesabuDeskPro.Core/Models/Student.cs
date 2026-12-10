using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Money;

namespace HesabuDeskPro.Core.Models;

public sealed class Student
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string AdmissionNumber { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Gender { get; set; } = "";
    public string FormClass { get; set; } = "";
    public string Stream { get; set; } = "";
    public BoardingStatus Boarding { get; set; } = BoardingStatus.Day;
    public string ParentName { get; set; } = "";
    public string GuardianKey { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Upi { get; set; } = "";
    public string AcademicYear { get; set; } = "";
    public int YearOfAdmission { get; set; }
    public StudentStatus Status { get; set; } = StudentStatus.Active;

    /// <summary>Cached ledger projection (charges, paid, arrears, advance); recomputed by services.</summary>
    public decimal Charged { get; set; }
    public decimal Paid { get; set; }
    public decimal Arrears => Money.Currency.Money(Charged - Paid);
    public decimal Advance { get; set; }
}
