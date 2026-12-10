using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class ReconciliationRepository
{
    public void Save(BankReconciliationRecord record) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO bank_reconciliations(id, period_label, statement_balance, book_balance, status, locked_by, locked_at, notes)
            VALUES ($id, $label, $stmt, $book, $status, $by, $at, $notes)
            ON CONFLICT(id) DO UPDATE SET statement_balance=excluded.statement_balance, book_balance=excluded.book_balance,
                status=excluded.status, locked_by=excluded.locked_by, locked_at=excluded.locked_at, notes=excluded.notes;
            """;
        cmd.Parameters.AddWithValue("$id", record.Id);
        cmd.Parameters.AddWithValue("$label", record.PeriodLabel);
        cmd.Parameters.AddWithValue("$stmt", Database.Decimal(record.StatementBalance));
        cmd.Parameters.AddWithValue("$book", Database.Decimal(record.BookBalance));
        cmd.Parameters.AddWithValue("$status", record.Status.ToString());
        cmd.Parameters.AddWithValue("$by", (object?)record.LockedBy ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$at", (object?)record.LockedAt?.ToString("O") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$notes", record.Notes);
        cmd.ExecuteNonQuery();
    });

    public List<BankReconciliationRecord> ListAll() => Database.Instance.Read(conn =>
    {
        var list = new List<BankReconciliationRecord>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, period_label, statement_balance, book_balance, status, locked_by, locked_at, notes
            FROM bank_reconciliations ORDER BY rowid DESC;
            """;
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new BankReconciliationRecord
            {
                Id = r.GetString(0),
                PeriodLabel = r.GetString(1),
                StatementBalance = Database.ParseDecimal(r[2]),
                BookBalance = Database.ParseDecimal(r[3]),
                Status = Enum.TryParse<ReconciliationStatus>(r.GetString(4), out var s) ? s : ReconciliationStatus.Draft,
                LockedBy = r.IsDBNull(5) ? null : r.GetString(5),
                LockedAt = r.IsDBNull(6) ? null : DateTimeOffset.TryParse(r.GetString(6), out var at) ? at : null,
                Notes = r.GetString(7)
            });
        return list;
    });
}
