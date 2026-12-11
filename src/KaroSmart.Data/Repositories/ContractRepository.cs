using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class ContractRepository
{
    public void Save(Contract contract) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO contracts(id, contract_number, supplier_id, supplier_name, tender_id, title,
                start_date, end_date, amount, status, signed_by)
            VALUES ($id, $no, $sid, $sname, $tid, $title, $start, $end, $amt, $status, $by)
            ON CONFLICT(id) DO UPDATE SET contract_number=excluded.contract_number, supplier_name=excluded.supplier_name,
                title=excluded.title, start_date=excluded.start_date, end_date=excluded.end_date,
                amount=excluded.amount, status=excluded.status, signed_by=excluded.signed_by;
            """;
        cmd.Parameters.AddWithValue("$id", contract.Id);
        cmd.Parameters.AddWithValue("$no", contract.ContractNumber);
        cmd.Parameters.AddWithValue("$sid", contract.SupplierId);
        cmd.Parameters.AddWithValue("$sname", contract.SupplierName);
        cmd.Parameters.AddWithValue("$tid", contract.TenderId);
        cmd.Parameters.AddWithValue("$title", contract.Title);
        cmd.Parameters.AddWithValue("$start", (object?)contract.StartDate.ToString("O") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$end", (object?)contract.EndDate.ToString("O") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$amt", Database.Decimal(contract.Amount));
        cmd.Parameters.AddWithValue("$status", contract.Status.ToString());
        cmd.Parameters.AddWithValue("$by", contract.SignedBy);
        cmd.ExecuteNonQuery();

        using var del = conn.CreateCommand();
        del.CommandText = "DELETE FROM contract_milestones WHERE contract_id = $c;";
        del.Parameters.AddWithValue("$c", contract.Id);
        del.ExecuteNonQuery();

        foreach (var m in contract.Milestones)
        {
            using var mc = conn.CreateCommand();
            mc.CommandText = """
                INSERT INTO contract_milestones(contract_id, title, due_date, amount, done)
                VALUES ($c, $title, $due, $amt, $done);
                """;
            mc.Parameters.AddWithValue("$c", contract.Id);
            mc.Parameters.AddWithValue("$title", m.Title);
            mc.Parameters.AddWithValue("$due", (object?)m.DueDate.ToString("O") ?? DBNull.Value);
            mc.Parameters.AddWithValue("$amt", Database.Decimal(m.Amount));
            mc.Parameters.AddWithValue("$done", m.Done ? 1 : 0);
            mc.ExecuteNonQuery();
        }
    });

    public List<Contract> ListAll() => Database.Instance.Read(conn =>
    {
        var list = new List<Contract>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, contract_number, supplier_id, supplier_name, tender_id, title, start_date, end_date,
                   amount, status, signed_by FROM contracts ORDER BY rowid DESC;
            """;
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Contract
            {
                Id = r.GetString(0),
                ContractNumber = r.GetString(1),
                SupplierId = r.GetString(2),
                SupplierName = r.GetString(3),
                TenderId = r.GetString(4),
                Title = r.GetString(5),
                StartDate = r.IsDBNull(6) ? DateOnly.MinValue : DateOnly.TryParse(r.GetString(6), out var s) ? s : DateOnly.MinValue,
                EndDate = r.IsDBNull(7) ? DateOnly.MinValue : DateOnly.TryParse(r.GetString(7), out var e) ? e : DateOnly.MinValue,
                Amount = Database.ParseDecimal(r[8]),
                Status = Enum.TryParse<ContractStatus>(r.GetString(9), out var st) ? st : ContractStatus.Draft,
                SignedBy = r.GetString(10)
            });
        }
        return list;
    });
}
