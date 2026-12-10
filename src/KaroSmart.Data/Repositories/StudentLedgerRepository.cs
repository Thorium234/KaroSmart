using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class StudentLedgerRepository
{
    public void UpsertCharge(StudentFeeLedgerRow row) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO student_fee_ledger(student_id, votehead_code, votehead_name, academic_year, term, charged, paid)
            VALUES ($s, $code, $name, $year, $term, $charged, 0)
            ON CONFLICT(student_id, votehead_code, academic_year, term) DO UPDATE SET
                charged = excluded.charged,
                votehead_name = excluded.votehead_name;
            """;
        Bind(conn, cmd, row);
        cmd.Parameters.AddWithValue("$charged", Database.Decimal(row.Charged));
        cmd.ExecuteNonQuery();
    });

    public void RecordPayment(string studentId, string voteheadCode, string academicYear, string term, decimal paid) =>
        Database.Instance.Write(conn =>
        {
            decimal existing = 0m;
            using (var query = conn.CreateCommand())
            {
                query.CommandText = "SELECT paid FROM student_fee_ledger WHERE student_id=$s AND votehead_code=$c AND academic_year=$y AND term=$t;";
                query.Parameters.AddWithValue("$s", studentId);
                query.Parameters.AddWithValue("$c", voteheadCode);
                query.Parameters.AddWithValue("$y", academicYear);
                query.Parameters.AddWithValue("$t", term);
                var raw = query.ExecuteScalar();
                if (raw is not null && raw != DBNull.Value) existing = Database.ParseDecimal(raw);
            }

            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO student_fee_ledger(student_id, votehead_code, votehead_name, academic_year, term, charged, paid)
                VALUES ($s, $code, '', $year, $term, 0, $paid)
                ON CONFLICT(student_id, votehead_code, academic_year, term) DO UPDATE SET paid = excluded.paid;
                """;
            cmd.Parameters.AddWithValue("$s", studentId);
            cmd.Parameters.AddWithValue("$code", voteheadCode);
            cmd.Parameters.AddWithValue("$year", academicYear);
            cmd.Parameters.AddWithValue("$term", term);
            cmd.Parameters.AddWithValue("$paid", Database.Decimal(existing + paid));
            cmd.ExecuteNonQuery();
        });

    public List<StudentFeeLedgerRow> ListByStudent(string studentId) => Database.Instance.Read(conn =>
    {
        var list = new List<StudentFeeLedgerRow>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, student_id, votehead_code, votehead_name, academic_year, term, charged, paid
            FROM student_fee_ledger WHERE student_id = $s ORDER BY votehead_code;
            """;
        cmd.Parameters.AddWithValue("$s", studentId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) list.Add(Map(reader));
        return list;
    });

    public bool HasCharges(string studentId) => Database.Instance.Read(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM student_fee_ledger WHERE student_id = $s;";
        cmd.Parameters.AddWithValue("$s", studentId);
        return Convert.ToInt64(cmd.ExecuteScalar()) > 0;
    });

    public decimal TotalCharged(string studentId) => Database.Instance.Read(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(SUM(CAST(charged AS REAL)),0) FROM student_fee_ledger WHERE student_id = $s;";
        cmd.Parameters.AddWithValue("$s", studentId);
        return Database.ParseDecimal(cmd.ExecuteScalar());
    });

    public decimal TotalPaid(string studentId) => Database.Instance.Read(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(SUM(CAST(paid AS REAL)),0) FROM student_fee_ledger WHERE student_id = $s;";
        cmd.Parameters.AddWithValue("$s", studentId);
        return Database.ParseDecimal(cmd.ExecuteScalar());
    });

    private static void Bind(Microsoft.Data.Sqlite.SqliteConnection conn, SqliteCommand cmd, StudentFeeLedgerRow row)
    {
        cmd.Parameters.AddWithValue("$s", row.StudentId);
        cmd.Parameters.AddWithValue("$code", row.VoteheadCode);
        cmd.Parameters.AddWithValue("$name", row.VoteheadName);
        cmd.Parameters.AddWithValue("$year", row.AcademicYear);
        cmd.Parameters.AddWithValue("$term", row.Term);
        cmd.Parameters.AddWithValue("$paid", Database.Decimal(row.Paid));
    }

    private static StudentFeeLedgerRow Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        StudentId = r.GetString(1),
        VoteheadCode = r.GetString(2),
        VoteheadName = r.GetString(3),
        AcademicYear = r.GetString(4),
        Term = r.GetString(5),
        Charged = Database.ParseDecimal(r[6]),
        Paid = Database.ParseDecimal(r[7])
    };
}
