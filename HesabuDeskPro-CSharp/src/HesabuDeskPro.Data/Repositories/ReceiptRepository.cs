using System.Globalization;
using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;
using Microsoft.Data.Sqlite;

namespace HesabuDeskPro.Data.Repositories;

public sealed class ReceiptRepository
{
    public string NextNumber()
    {
        var period = DateTime.Now.ToString("yyyyMM", CultureInfo.InvariantCulture);
        return Database.Instance.Write(conn =>
        {
            using var bump = conn.CreateCommand();
            bump.CommandText = """
                INSERT INTO receipt_sequence(period, next_value) VALUES ($p, 2)
                ON CONFLICT(period) DO UPDATE SET next_value = next_value + 1;
                """;
            bump.Parameters.AddWithValue("$p", period);
            bump.ExecuteNonQuery();

            using var query = conn.CreateCommand();
            query.CommandText = "SELECT next_value FROM receipt_sequence WHERE period = $p;";
            query.Parameters.AddWithValue("$p", period);
            var value = Convert.ToInt64(query.ExecuteScalar());
            return $"R-{period}-{value:D4}";
        });
    }

    public void Save(Receipt receipt) => Database.Instance.Write(conn =>
    {
        using var main = conn.CreateCommand();
        main.CommandText = """
            INSERT INTO receipts(id, receipt_number, student_id, student_name, date, mode, amount, reference, created_by, integrity_hash)
            VALUES ($id, $no, $sid, $sname, $date, $mode, $amount, $ref, $by, $hash);
            """;
        main.Parameters.AddWithValue("$id", receipt.Id);
        main.Parameters.AddWithValue("$no", receipt.ReceiptNumber);
        main.Parameters.AddWithValue("$sid", receipt.StudentId);
        main.Parameters.AddWithValue("$sname", receipt.StudentName);
        main.Parameters.AddWithValue("$date", receipt.Date.ToString("O"));
        main.Parameters.AddWithValue("$mode", receipt.Mode.ToString());
        main.Parameters.AddWithValue("$amount", Database.Decimal(receipt.Amount));
        main.Parameters.AddWithValue("$ref", receipt.Reference);
        main.Parameters.AddWithValue("$by", receipt.CreatedBy);
        main.Parameters.AddWithValue("$hash", (object?)receipt.IntegrityHash ?? DBNull.Value);
        main.ExecuteNonQuery();

        foreach (var line in receipt.Lines)
        {
            using var lineCmd = conn.CreateCommand();
            lineCmd.CommandText = """
                INSERT INTO receipt_lines(receipt_id, votehead_code, votehead_name, outstanding_before, applied, outstanding_after)
                VALUES ($r, $code, $name, $before, $applied, $after);
                """;
            lineCmd.Parameters.AddWithValue("$r", receipt.Id);
            lineCmd.Parameters.AddWithValue("$code", line.VoteheadCode);
            lineCmd.Parameters.AddWithValue("$name", line.VoteheadName);
            lineCmd.Parameters.AddWithValue("$before", Database.Decimal(line.OutstandingBefore));
            lineCmd.Parameters.AddWithValue("$applied", Database.Decimal(line.Applied));
            lineCmd.Parameters.AddWithValue("$after", Database.Decimal(line.OutstandingAfter));
            lineCmd.ExecuteNonQuery();
        }

        foreach (var alloc in receipt.Allocations)
        {
            using var allocCmd = conn.CreateCommand();
            allocCmd.CommandText = """
                INSERT INTO fee_allocations(receipt_id, code, name, due, applied)
                VALUES ($r, $code, $name, $due, $applied);
                """;
            allocCmd.Parameters.AddWithValue("$r", receipt.Id);
            allocCmd.Parameters.AddWithValue("$code", alloc.Code);
            allocCmd.Parameters.AddWithValue("$name", alloc.Name);
            allocCmd.Parameters.AddWithValue("$due", Database.Decimal(alloc.Due));
            allocCmd.Parameters.AddWithValue("$applied", Database.Decimal(alloc.Applied));
            allocCmd.ExecuteNonQuery();
        }
    });

    public List<Receipt> Recent(int limit) => Database.Instance.Read(conn =>
    {
        var list = new List<Receipt>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, receipt_number, student_id, student_name, date, mode, amount, reference, created_by, integrity_hash " +
                          "FROM receipts ORDER BY date DESC, rowid DESC LIMIT $n;";
        cmd.Parameters.AddWithValue("$n", limit);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Receipt
            {
                Id = reader.GetString(0),
                ReceiptNumber = reader.GetString(1),
                StudentId = reader.GetString(2),
                StudentName = reader.GetString(3),
                Date = DateOnly.TryParse(reader.GetString(4), out var d) ? d : DateOnly.FromDateTime(DateTime.Now),
                Mode = Enum.Parse<PaymentMode>(reader.GetString(5)),
                Amount = Database.ParseDecimal(reader[6]),
                Reference = reader.GetString(7),
                CreatedBy = reader.GetString(8),
                IntegrityHash = reader.IsDBNull(9) ? null : reader.GetString(9)
            });
        }
        return list;
    });
}
