namespace KaroSmart.Core.Models;

/// <summary>Soft-deleted student snapshot for the recycle bin (port of model/student/DeletedStudent.java).</summary>
public sealed class DeletedStudentRecord
{
    public long Id { get; set; }
    public string StudentId { get; set; } = "";
    public string AdmissionNumber { get; set; } = "";
    public string FullName { get; set; } = "";
    public string SnapshotJson { get; set; } = "";
    public DateTimeOffset DeletedAt { get; set; } = DateTimeOffset.UtcNow;
    public string DeletedBy { get; set; } = "";
    public int RestoreCount { get; set; }
}
