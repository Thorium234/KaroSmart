using System.Text.RegularExpressions;
using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;

namespace KaroSmart.Services.School;

/// <summary>
/// Term periods, calendar events, and end-of-term rollover.
/// Port of service/school/AcademicCalendarService.java (validation and promotion rules).
/// </summary>
public sealed partial class AcademicCalendarService
{
    private static readonly Regex FormPattern = MyFormRegex();
    private static readonly Regex GradePattern = MyGradeRegex();
    private const int MaxForm = 6;
    private const int MaxGrade = 12;

    private readonly SchoolRepository _school;
    private readonly StudentRepository _students;
    private readonly AuditRepository _audit;

    public AcademicCalendarService(SchoolRepository school, StudentRepository students, AuditRepository audit)
    {
        _school = school;
        _students = students;
        _audit = audit;
    }

    public List<TermPeriod> Terms() => _school.ListTerms();
    public List<CalendarEventItem> Events() => _school.ListEvents();

    public List<string> AddPeriod(AcademicTerm term, DateOnly start, DateOnly end)
    {
        RoleGuard.RequireDataEntry();
        var errors = new List<string>();
        if (end <= start) errors.Add("End date must be after the start date.");
        if (_school.ListTerms().Any(t => t.Term == term &&
            (start <= t.End && end >= t.Start)))
            errors.Add("This term overlaps an existing period.");
        if (errors.Count > 0) return errors;

        var status = start <= DateOnly.FromDateTime(DateTime.Now) && end >= DateOnly.FromDateTime(DateTime.Now)
            ? TermStatus.Active : TermStatus.Planned;
        _school.AddTerm(new TermPeriod { Term = term, Start = start, End = end, Status = status });
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "TERM_PERIOD_ADDED", Detail = $"{term} {start:yyyy-MM-dd}..{end:yyyy-MM-dd}", Category = "SCHOOL" });
        return errors;
    }

    public void AddEvent(string title, DateOnly date, CalendarCategory category, string description)
    {
        RoleGuard.RequireDataEntry();
        if (string.IsNullOrWhiteSpace(title)) throw new InvalidOperationException("Event title is required.");
        _school.AddEvent(new CalendarEventItem { Title = title, EventDate = date, Category = category, Description = description });
    }

    /// <summary>Closes past terms, promotes surviving students, graduates Form 6 / Grade 12 leavers.</summary>
    public string Rollover()
    {
        RoleGuard.RequireFinanceAdmin();
        var today = DateOnly.FromDateTime(DateTime.Now);
        int closed = 0, promoted = 0, graduated = 0;

        foreach (var term in _school.ListTerms().Where(t => t.End < today && t.Status != TermStatus.Ended))
        {
            _school.UpdateTermStatus(term.Id, TermStatus.Ended);
            closed++;
        }

        foreach (var student in _students.ListAll().Where(s => s.Status == StudentStatus.Active))
        {
            if (TryPromote(student)) promoted++;
            else if (IsLeaver(student.FormClass)) { student.Status = StudentStatus.Graduated; graduated++; }
            _students.Upsert(student);
        }

        var summary = $"Rollover: {closed} term(s) closed, {promoted} promoted, {graduated} graduated.";
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "CALENDAR_ROLLOVER", Detail = summary, Category = "SCHOOL" });
        return summary;
    }

    private bool TryPromote(Student student)
    {
        var match = FormPattern.Match(student.FormClass);
        if (match.Success && int.TryParse(match.Groups[2].Value, out var form) && form < MaxForm)
        {
            student.FormClass = student.FormClass[..match.Groups[2].Index] + (form + 1) + student.FormClass[(match.Groups[2].Index + match.Groups[2].Length)..];
            return true;
        }
        match = GradePattern.Match(student.FormClass);
        if (match.Success && int.TryParse(match.Groups[2].Value, out var grade) && grade < MaxGrade)
        {
            student.FormClass = student.FormClass[..match.Groups[2].Index] + (grade + 1) + student.FormClass[(match.Groups[2].Index + match.Groups[2].Length)..];
            return true;
        }
        return false;
    }

    private static bool IsLeaver(string formClass)
    {
        var form = FormPattern.Match(formClass);
        if (form.Success && int.TryParse(form.Groups[2].Value, out var f)) return f >= MaxForm;
        var grade = GradePattern.Match(formClass);
        if (grade.Success && int.TryParse(grade.Groups[2].Value, out var g)) return g >= MaxGrade;
        return false;
    }

    [GeneratedRegex("(?i)(form\\s*)(\\d+)")] private static partial Regex MyFormRegex();
    [GeneratedRegex("(?i)(grade\\s*)(\\d+)")] private static partial Regex MyGradeRegex();
}
