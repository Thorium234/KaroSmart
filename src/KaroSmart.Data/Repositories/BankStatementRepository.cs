using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class BankStatementRepository
{
    public void Add(BankStatementEntry entry) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO bank_statement_entries(entry_date, description, reference, direction, amount, status, match_ref, imported_at, imported_by)
            VALUES ($date, $desc, $ref, $dir, $amt, $status, $match, $at, $by);
            """;
        Bind(cmd, entry);
        cmd.ExecuteNonQuery();
    });

    public void AddRange(IEnumerable<BankStatementEntry> entries) => Database.Instance.Write(conn =>
    {
        foreach (var entry in entries)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO bank_statement_entries(entry_date, description, reference, direction, amount, status, match_ref, imported_at, imported_by)
                VALUES ($date, $desc, $ref, $dir, $amt, $status, $match, $at, $by);
                """;
            Bind(cmd, entry);
            cmd.ExecuteNonQuery();
        }
    });

    public void MarkMatched(long id, string matchRef) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE bank_statement_entries SET status=$status, match_ref=$ref WHERE id=$id;";
        cmd.Parameters.AddWithValue("$status", MatchStatus.Matched.ToString());
        cmd.Parameters.AddWithValue("$ref", matchRef);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    });

    public List<BankStatementEntry> ListAll() => Database.Instance.Read(conn =>
    {
        var list = new List<BankStatementEntry>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, entry_date, description, reference, direction, amount, status, match_ref, imported_at, imported_by
            FROM bank_statement_entries ORDER BY entry_date DESC, rowid DESC;
            """;
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(Map(r));
        return list;
    });

    private static void Bind(SqliteCommand cmd, BankStatementEntry e)
    {
        cmd.Parameters.AddWithValue("$date", e.EntryDate.ToString("O"));
        cmd.Parameters.AddWithValue("$desc", e.Description);
        cmd.Parameters.AddWithValue("$ref", e.Reference);
        cmd.Parameters.AddWithValue("$dir", e.Direction.ToString());
        cmd.Parameters.AddWithValue("$amt", Database.Decimal(e.Amount));
        cmd.Parameters.AddWithValue("$status", e.Status.ToString());
        cmd.Parameters.AddWithValue("$match", e.MatchRef);
        cmd.Parameters.AddWithValue("$at", e.ImportedAt.ToString("O"));
        cmd.Parameters.AddWithValue("$by", e.ImportedBy);
    }

    private static BankStatementEntry Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        EntryDate = DateOnly.TryParse(r.GetString(1), out var d) ? d : DateOnly.FromDateTime(DateTime.Now),
        Description = r.GetString(2),
        Reference = r.GetString(3),
        Direction = Enum.TryParse<StatementDirection>(r.GetString(4), out var dir) ? dir : StatementDirection.Credit,
        Amount = Database.ParseDecimal(r[5]),
        Status = Enum.TryParse<MatchStatus>(r.GetString(6), out var s) ? s : MatchStatus.Unmatched,
        MatchRef = r.GetString(7),
        ImportedAt = DateTimeOffset.TryParse(r.GetString(8), out var at) ? at : DateTimeOffset.UtcNow,
        ImportedBy = r.GetString(9)
    };
}
