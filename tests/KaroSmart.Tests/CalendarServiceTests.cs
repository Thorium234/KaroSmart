using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;
using KaroSmart.Services;
using KaroSmart.Services.School;
using Xunit;

namespace KaroSmart.Tests;

public class CalendarServiceTests : IDisposable
{
    private readonly string _dir;
    private readonly SchoolRepository _school = new();
    private readonly StudentRepository _students = new();
    private readonly AuditRepository _audit = new();
    private readonly AcademicCalendarService _calendar;

    public CalendarServiceTests()
    {
        _dir = TestDb.NewTempDirectory();
        TestDb.Initialize(_dir);
        CurrentSession.SignIn("admin", "Admin", UserRole.Admin);
        _calendar = new AcademicCalendarService(_school, _students, _audit);
    }

    [Fact]
    public void PastTermClosesAndFormPromotes()
    {
        var errors = _calendar.AddPeriod(AcademicTerm.Term2,
            new DateOnly(2025, 1, 10), new DateOnly(2025, 4, 30));
        Assert.Empty(errors);

        var student = new Student { AdmissionNumber = "C-1", FullName = "Promoted Pat", FormClass = "Form 1", Status = StudentStatus.Active };
        _students.Upsert(student);

        var summary = _calendar.Rollover();
        Assert.Contains("closed", summary);

        var stored = _students.FindById(student.Id)!;
        Assert.Equal("Form 2", stored.FormClass);
    }

    [Fact]
    public void InvalidPeriodDatesAreRejected()
    {
        var errors = _calendar.AddPeriod(AcademicTerm.Term1,
            new DateOnly(2026, 12, 31), new DateOnly(2026, 1, 1));
        Assert.NotEmpty(errors);
    }

    public void Dispose()
    {
        CurrentSession.SignOut();
        TestDb.Cleanup(_dir);
    }
}
