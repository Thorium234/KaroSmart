using HesabuDeskPro.Core.Models;

namespace HesabuDeskPro.Data.Repositories;

public sealed class AuditRepository
{
    public void Log(AuditEntry entry) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO audit_log(at, actor, action, detail, category)
            VALUES ($at, $actor, $action, $detail, $cat);
            """;
        cmd.Parameters.AddWithValue("$at", entry.At.ToString("O"));
        cmd.Parameters.AddWithValue("$actor", entry.Actor);
        cmd.Parameters.AddWithValue("$action", entry.Action);
        cmd.Parameters.AddWithValue("$detail", entry.Detail);
        cmd.Parameters.AddWithValue("$cat", entry.Category);
        cmd.ExecuteNonQuery();
    });

    public List<AuditEntry> Recent(int limit) => Database.Instance.Read(conn =>
    {
        var list = new List<AuditEntry>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, at, actor, action, detail, category FROM audit_log ORDER BY rowid DESC LIMIT $n;";
        cmd.Parameters.AddWithValue("$n", limit);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new AuditEntry
            {
                Id = reader.GetInt64(0),
                At = DateTimeOffset.TryParse(reader.GetString(1), out var dt) ? dt : DateTimeOffset.UtcNow,
                Actor = reader.GetString(2),
                Action = reader.GetString(3),
                Detail = reader.GetString(4),
                Category = reader.GetString(5)
            });
        }
        return list;
    });
}
