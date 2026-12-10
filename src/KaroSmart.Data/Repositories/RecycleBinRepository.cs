using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class RecycleBinRepository
{
    public void Insert(DeletedStudentRecord record) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO deleted_students(student_id, adm_no, full_name, snapshot_json, deleted_at, deleted_by, restore_count)
            VALUES ($sid, $adm, $name, $json, $at, $by, 0);
            """;
        cmd.Parameters.AddWithValue("$sid", record.StudentId);
        cmd.Parameters.AddWithValue("$adm", record.AdmissionNumber);
        cmd.Parameters.AddWithValue("$name", record.FullName);
        cmd.Parameters.AddWithValue("$json", record.SnapshotJson);
        cmd.Parameters.AddWithValue("$at", record.DeletedAt.ToString("O"));
        cmd.Parameters.AddWithValue("$by", record.DeletedBy);
        cmd.ExecuteNonQuery();
    });

    public List<DeletedStudentRecord> ListAll() => Database.Instance.Read(conn =>
    {
        var list = new List<DeletedStudentRecord>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, student_id, adm_no, full_name, snapshot_json, deleted_at, deleted_by, restore_count
            FROM deleted_students ORDER BY rowid DESC;
            """;
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new DeletedStudentRecord
            {
                Id = r.GetInt64(0),
                StudentId = r.GetString(1),
                AdmissionNumber = r.GetString(2),
                FullName = r.GetString(3),
                SnapshotJson = r.GetString(4),
                DeletedAt = DateTimeOffset.TryParse(r.GetString(5), out var at) ? at : DateTimeOffset.UtcNow,
                DeletedBy = r.GetString(6),
                RestoreCount = r.GetInt32(7)
            });
        return list;
    });

    public void IncrementRestoreCount(long id) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE deleted_students SET restore_count = restore_count + 1 WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    });

    public bool Purge(long id) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM deleted_students WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        return cmd.ExecuteNonQuery() > 0;
    });
}
