using System.Text.Json;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;

namespace KaroSmart.Services;

/// <summary>
/// Soft-delete recycle bin: student snapshot JSON, restore, and permanent purge.
/// Port of service/RecycleBinStore + ui/recyclebin flow.
/// </summary>
public sealed class RecycleBinService
{
    private readonly RecycleBinRepository _bin;
    private readonly StudentRepository _students;
    private readonly AuditRepository _audit;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public RecycleBinService(RecycleBinRepository bin, StudentRepository students, AuditRepository audit)
    {
        _bin = bin;
        _students = students;
        _audit = audit;
    }

    public List<DeletedStudentRecord> List() => _bin.ListAll();

    public void SoftDelete(string studentId)
    {
        RoleGuard.RequireDataEntry();
        var student = _students.FindById(studentId) ?? throw new InvalidOperationException("Student not found.");
        var snapshot = JsonSerializer.Serialize(student, JsonOptions);
        _bin.Insert(new DeletedStudentRecord
        {
            StudentId = student.Id,
            AdmissionNumber = student.AdmissionNumber,
            FullName = student.FullName,
            SnapshotJson = snapshot,
            DeletedBy = CurrentSession.Username
        });
        _students.Delete(studentId);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "STUDENT_SOFT_DELETED", Detail = student.AdmissionNumber, Category = "RECYCLE_BIN" });
    }

    public Student Restore(long recordId)
    {
        RoleGuard.RequireDataEntry();
        var record = _bin.ListAll().FirstOrDefault(r => r.Id == recordId)
            ?? throw new InvalidOperationException("Record not found in recycle bin.");
        var student = JsonSerializer.Deserialize<Student>(record.SnapshotJson, JsonOptions)
            ?? throw new InvalidOperationException("Snapshot could not be read.");
        _students.Upsert(student);
        _bin.IncrementRestoreCount(recordId);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "STUDENT_RESTORED", Detail = student.AdmissionNumber, Category = "RECYCLE_BIN" });
        return student;
    }

    public void Purge(long recordId)
    {
        RoleGuard.RequireAdministrator();
        _bin.Purge(recordId);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "RECYCLE_BIN_PURGED", Detail = recordId.ToString(), Category = "RECYCLE_BIN" });
    }
}
