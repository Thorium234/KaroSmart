using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;
using HesabuDeskPro.Data.Repositories;

namespace HesabuDeskPro.Services;

public sealed class StudentService
{
    private readonly StudentRepository _students;
    private readonly AuditRepository _audit;

    public StudentService(StudentRepository students, AuditRepository audit)
    {
        _students = students;
        _audit = audit;
    }

    public List<Student> List() => _students.ListAll();

    public Student Add(Student student)
    {
        RoleGuard.RequireDataEntry();
        if (string.IsNullOrWhiteSpace(student.AdmissionNumber))
            throw new InvalidOperationException("Admission number is required.");
        if (string.IsNullOrWhiteSpace(student.FullName))
            throw new InvalidOperationException("Student name is required.");
        if (_students.FindByAdmNo(student.AdmissionNumber) is not null)
            throw new InvalidOperationException("Admission number already exists.");
        _students.Upsert(student);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "STUDENT_CREATED", Detail = student.AdmissionNumber, Category = "MASTER_DATA" });
        return student;
    }

    public void Update(Student student)
    {
        RoleGuard.RequireDataEntry();
        _students.Upsert(student);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "STUDENT_UPDATED", Detail = student.AdmissionNumber, Category = "MASTER_DATA" });
    }

    public void Delete(string id)
    {
        RoleGuard.RequireDataEntry();
        var student = _students.FindById(id) ?? throw new InvalidOperationException("Student not found.");
        _students.Delete(id);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "STUDENT_DELETED", Detail = student.AdmissionNumber, Category = "MASTER_DATA" });
    }

    public Student? FindByAdmNo(string admNo) => _students.FindByAdmNo(admNo);
}
