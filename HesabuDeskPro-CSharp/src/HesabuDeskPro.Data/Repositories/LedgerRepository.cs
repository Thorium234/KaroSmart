using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;
using Microsoft.Data.Sqlite;

namespace HesabuDeskPro.Data.Repositories;

public sealed class LedgerRepository
{
    public const string GenesisHash = "0000000000000000000000000000000000000000000000000000000000000000";

    public string LastHash() => Database.Instance.Read(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT hash FROM ledger_entries ORDER BY rowid DESC LIMIT 1;";
        var value = cmd.ExecuteScalar() as string;
        return string.IsNullOrWhiteSpace(value) ? GenesisHash : value;
    });

    public void Post(FinancialTransaction tx, LedgerEntry entry) => Database.Instance.Write(conn =>
    {
        using var txCmd = conn.CreateCommand();
        txCmd.CommandText = """
            INSERT INTO financial_transactions(id, date, type, account_type, votehead_code, reference,
                description, debit, credit, student_id, receipt_id, voucher_id, created_by, created_at)
            VALUES ($id, $date, $type, $acc, $vote, $ref, $desc, $debit, $credit, $sid, $rid, $vid, $by, $at);
            """;
        txCmd.Parameters.AddWithValue("$id", tx.Id);
        txCmd.Parameters.AddWithValue("$date", tx.Date.ToString("O"));
        txCmd.Parameters.AddWithValue("$type", tx.Type.ToString());
        txCmd.Parameters.AddWithValue("$acc", tx.AccountType.ToString());
        txCmd.Parameters.AddWithValue("$vote", tx.VoteheadCode);
        txCmd.Parameters.AddWithValue("$ref", tx.Reference);
        txCmd.Parameters.AddWithValue("$desc", tx.Description);
        txCmd.Parameters.AddWithValue("$debit", Database.Decimal(tx.Debit));
        txCmd.Parameters.AddWithValue("$credit", Database.Decimal(tx.Credit));
        txCmd.Parameters.AddWithValue("$sid", (object?)tx.StudentId ?? DBNull.Value);
        txCmd.Parameters.AddWithValue("$rid", (object?)tx.ReceiptId ?? DBNull.Value);
        txCmd.Parameters.AddWithValue("$vid", (object?)tx.VoucherId ?? DBNull.Value);
        txCmd.Parameters.AddWithValue("$by", tx.CreatedBy);
        txCmd.Parameters.AddWithValue("$at", tx.CreatedAt.ToString("O"));
        txCmd.ExecuteNonQuery();

        using var ledgerCmd = conn.CreateCommand();
        ledgerCmd.CommandText = """
            INSERT INTO ledger_entries(id, date, account_type, votehead_code, reference, description,
                debit, credit, transaction_id, previous_hash, hash)
            VALUES ($id, $date, $acc, $vote, $ref, $desc, $debit, $credit, $tx, $prev, $hash);
            """;
        ledgerCmd.Parameters.AddWithValue("$id", entry.Id);
        ledgerCmd.Parameters.AddWithValue("$date", entry.Date.ToString("O"));
        ledgerCmd.Parameters.AddWithValue("$acc", entry.AccountType.ToString());
        ledgerCmd.Parameters.AddWithValue("$vote", entry.VoteheadCode);
        ledgerCmd.Parameters.AddWithValue("$ref", entry.Reference);
        ledgerCmd.Parameters.AddWithValue("$desc", entry.Description);
        ledgerCmd.Parameters.AddWithValue("$debit", Database.Decimal(entry.Debit));
        ledgerCmd.Parameters.AddWithValue("$credit", Database.Decimal(entry.Credit));
        ledgerCmd.Parameters.AddWithValue("$tx", entry.TransactionId);
        ledgerCmd.Parameters.AddWithValue("$prev", entry.PreviousHash);
        ledgerCmd.Parameters.AddWithValue("$hash", entry.Hash);
        ledgerCmd.ExecuteNonQuery();
    });

    public List<LedgerEntry> Recent(int limit) => Database.Instance.Read(conn =>
    {
        var list = new List<LedgerEntry>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, date, account_type, votehead_code, reference, description, debit, credit, " +
                          "transaction_id, previous_hash, hash FROM ledger_entries ORDER BY rowid DESC LIMIT $n;";
        cmd.Parameters.AddWithValue("$n", limit);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new LedgerEntry
            {
                Id = reader.GetString(0),
                Date = DateOnly.TryParse(reader.GetString(1), out var d) ? d : DateOnly.FromDateTime(DateTime.Now),
                AccountType = Enum.Parse<AccountType>(reader.GetString(2)),
                VoteheadCode = reader.GetString(3),
                Reference = reader.GetString(4),
                Description = reader.GetString(5),
                Debit = Database.ParseDecimal(reader[6]),
                Credit = Database.ParseDecimal(reader[7]),
                TransactionId = reader.GetString(8),
                PreviousHash = reader.GetString(9),
                Hash = reader.GetString(10)
            });
        }
        return list;
    });
}
