using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class VoucherRepository
{
    public void UpsertCreditor(Creditor c) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO creditors(id, name, phone, description, email, address)
            VALUES ($id, $name, $phone, $desc, $email, $addr)
            ON CONFLICT(id) DO UPDATE SET name=excluded.name, phone=excluded.phone, description=excluded.description,
                email=excluded.email, address=excluded.address;
            """;
        cmd.Parameters.AddWithValue("$id", c.Id);
        cmd.Parameters.AddWithValue("$name", c.Name);
        cmd.Parameters.AddWithValue("$phone", c.Phone);
        cmd.Parameters.AddWithValue("$desc", c.Description);
        cmd.Parameters.AddWithValue("$email", c.Email);
        cmd.Parameters.AddWithValue("$addr", c.Address);
        cmd.ExecuteNonQuery();
    });

    public List<Creditor> ListCreditors() => Database.Instance.Read(conn =>
    {
        var list = new List<Creditor>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, name, phone, description, email, address FROM creditors ORDER BY name;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Creditor
            {
                Id = r.GetString(0),
                Name = r.GetString(1),
                Phone = r.GetString(2),
                Description = r.GetString(3),
                Email = r.GetString(4),
                Address = r.GetString(5)
            });
        return list;
    });

    public void AddCommitment(Commitment c) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO commitments(id, creditor_id, votehead_code, amount, date, description)
            VALUES ($id, $cid, $vote, $amt, $date, $desc);
            """;
        cmd.Parameters.AddWithValue("$id", c.Id);
        cmd.Parameters.AddWithValue("$cid", c.CreditorId);
        cmd.Parameters.AddWithValue("$vote", c.VoteheadCode);
        cmd.Parameters.AddWithValue("$amt", Database.Decimal(c.Amount));
        cmd.Parameters.AddWithValue("$date", c.Date.ToString("O"));
        cmd.Parameters.AddWithValue("$desc", c.Description);
        cmd.ExecuteNonQuery();
    });

    public List<Commitment> ListCommitments() => Database.Instance.Read(conn =>
    {
        var list = new List<Commitment>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, creditor_id, votehead_code, amount, date, description FROM commitments ORDER BY rowid DESC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Commitment
            {
                Id = r.GetString(0),
                CreditorId = r.GetString(1),
                VoteheadCode = r.GetString(2),
                Amount = Database.ParseDecimal(r[3]),
                Date = DateOnly.TryParse(r.GetString(4), out var d) ? d : DateOnly.FromDateTime(DateTime.Now),
                Description = r.GetString(5)
            });
        return list;
    });

    public string NextVoucherNumber() => Database.Instance.Write(conn =>
    {
        var period = DateTime.Now.ToString("yyyyMM");
        using var bump = conn.CreateCommand();
        bump.CommandText = """
            INSERT INTO receipt_sequence(period, next_value) VALUES ($p, 2)
            ON CONFLICT(period) DO UPDATE SET next_value = next_value + 1;
            """;
        bump.Parameters.AddWithValue("$p", "PV-" + period);
        bump.ExecuteNonQuery();

        using var q = conn.CreateCommand();
        q.CommandText = "SELECT next_value FROM receipt_sequence WHERE period = $p;";
        q.Parameters.AddWithValue("$p", "PV-" + period);
        var value = Convert.ToInt64(q.ExecuteScalar());
        return $"PV-{period}-{value:D4}";
    });

    public void SaveVoucher(PaymentVoucher v) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO payment_vouchers(id, number, payee, votehead_code, amount, status, date, description, approved_by, posted_by)
            VALUES ($id, $no, $payee, $vote, $amt, $status, $date, $desc, $approved, $posted)
            ON CONFLICT(id) DO UPDATE SET number=excluded.number, payee=excluded.payee, votehead_code=excluded.votehead_code,
                amount=excluded.amount, status=excluded.status, date=excluded.date, description=excluded.description,
                approved_by=excluded.approved_by, posted_by=excluded.posted_by;
            """;
        cmd.Parameters.AddWithValue("$id", v.Id);
        cmd.Parameters.AddWithValue("$no", v.Number);
        cmd.Parameters.AddWithValue("$payee", v.Payee);
        cmd.Parameters.AddWithValue("$vote", v.VoteheadCode);
        cmd.Parameters.AddWithValue("$amt", Database.Decimal(v.Amount));
        cmd.Parameters.AddWithValue("$status", v.Status.ToString());
        cmd.Parameters.AddWithValue("$date", v.Date.ToString("O"));
        cmd.Parameters.AddWithValue("$desc", v.Description);
        cmd.Parameters.AddWithValue("$approved", (object?)v.ApprovedBy ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$posted", (object?)v.PostedBy ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    });

    public List<PaymentVoucher> ListVouchers() => Database.Instance.Read(conn =>
    {
        var list = new List<PaymentVoucher>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, number, payee, votehead_code, amount, status, date, description, approved_by, posted_by
            FROM payment_vouchers ORDER BY rowid DESC;
            """;
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new PaymentVoucher
            {
                Id = r.GetString(0),
                Number = r.GetString(1),
                Payee = r.GetString(2),
                VoteheadCode = r.GetString(3),
                Amount = Database.ParseDecimal(r[4]),
                Status = Enum.TryParse<VoucherStatus>(r.GetString(5), out var s) ? s : VoucherStatus.Draft,
                Date = DateOnly.TryParse(r.GetString(6), out var d) ? d : DateOnly.FromDateTime(DateTime.Now),
                Description = r.GetString(7),
                ApprovedBy = r.IsDBNull(8) ? null : r.GetString(8),
                PostedBy = r.IsDBNull(9) ? null : r.GetString(9)
            });
        return list;
    });
}
