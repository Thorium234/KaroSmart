using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class TenderRepository
{
    public void Save(Tender tender) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO tenders(id, tender_number, title, category, tender_type, status, published_on, closing_on, description)
            VALUES ($id, $no, $title, $cat, $type, $status, $pub, $close, $desc)
            ON CONFLICT(id) DO UPDATE SET tender_number=excluded.tender_number, title=excluded.title,
                category=excluded.category, tender_type=excluded.tender_type, status=excluded.status,
                published_on=excluded.published_on, closing_on=excluded.closing_on, description=excluded.description;
            """;
        BindTender(cmd, tender);
        cmd.ExecuteNonQuery();
    });

    public List<Tender> ListTenders() => Database.Instance.Read(conn =>
    {
        var list = new List<Tender>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, tender_number, title, category, tender_type, status, published_on, closing_on, description FROM tenders ORDER BY rowid DESC;";
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(MapTender(r));
        return list;
    });

    public void SaveBid(TenderBid bid) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO tender_bids(id, tender_id, supplier_id, supplier_name, amount, submitted_on,
                technical_score, financial_score, status, notes)
            VALUES ($id, $t, $sid, $sname, $amt, $on, $tech, $fin, $status, $notes)
            ON CONFLICT(id) DO UPDATE SET amount=excluded.amount, technical_score=excluded.technical_score,
                financial_score=excluded.financial_score, status=excluded.status, notes=excluded.notes;
            """;
        cmd.Parameters.AddWithValue("$id", bid.Id);
        cmd.Parameters.AddWithValue("$t", bid.TenderId);
        cmd.Parameters.AddWithValue("$sid", bid.SupplierId);
        cmd.Parameters.AddWithValue("$sname", bid.SupplierName);
        cmd.Parameters.AddWithValue("$amt", Database.Decimal(bid.Amount));
        cmd.Parameters.AddWithValue("$on", bid.SubmittedOn.ToString("O"));
        cmd.Parameters.AddWithValue("$tech", Database.Decimal(bid.TechnicalScore));
        cmd.Parameters.AddWithValue("$fin", Database.Decimal(bid.FinancialScore));
        cmd.Parameters.AddWithValue("$status", bid.Status.ToString());
        cmd.Parameters.AddWithValue("$notes", bid.Notes);
        cmd.ExecuteNonQuery();
    });

    public List<TenderBid> ListBids(string tenderId) => Database.Instance.Read(conn =>
    {
        var list = new List<TenderBid>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, tender_id, supplier_id, supplier_name, amount, submitted_on, technical_score, financial_score, status, notes
            FROM tender_bids WHERE tender_id = $t ORDER BY rowid;
            """;
        cmd.Parameters.AddWithValue("$t", tenderId);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new TenderBid
            {
                Id = r.GetString(0),
                TenderId = r.GetString(1),
                SupplierId = r.GetString(2),
                SupplierName = r.GetString(3),
                Amount = Database.ParseDecimal(r[4]),
                SubmittedOn = DateOnly.TryParse(r.GetString(5), out var d) ? d : DateOnly.FromDateTime(DateTime.Now),
                TechnicalScore = Database.ParseDecimal(r[6]),
                FinancialScore = Database.ParseDecimal(r[7]),
                Status = Enum.TryParse<BidStatus>(r.GetString(8), out var b) ? b : BidStatus.Pending,
                Notes = r.GetString(9)
            });
        }
        return list;
    });

    public void SaveAward(TenderAward award) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO tender_awards(id, tender_id, bid_id, supplier_id, awarded_amount, awarded_on, note)
            VALUES ($id, $t, $bid, $sid, $amt, $on, $note)
            ON CONFLICT(id) DO UPDATE SET awarded_amount=excluded.awarded_amount, note=excluded.note;
            """;
        cmd.Parameters.AddWithValue("$id", award.Id);
        cmd.Parameters.AddWithValue("$t", award.TenderId);
        cmd.Parameters.AddWithValue("$bid", award.BidId);
        cmd.Parameters.AddWithValue("$sid", award.SupplierId);
        cmd.Parameters.AddWithValue("$amt", Database.Decimal(award.AwardedAmount));
        cmd.Parameters.AddWithValue("$on", award.AwardedOn.ToString("O"));
        cmd.Parameters.AddWithValue("$note", award.Note);
        cmd.ExecuteNonQuery();
    });

    private static void BindTender(SqliteCommand cmd, Tender t)
    {
        cmd.Parameters.AddWithValue("$id", t.Id);
        cmd.Parameters.AddWithValue("$no", t.TenderNumber);
        cmd.Parameters.AddWithValue("$title", t.Title);
        cmd.Parameters.AddWithValue("$cat", t.Category.ToString());
        cmd.Parameters.AddWithValue("$type", t.Type.ToString());
        cmd.Parameters.AddWithValue("$status", t.Status.ToString());
        cmd.Parameters.AddWithValue("$pub", (object?)t.PublishedOn.ToString("O") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$close", (object?)t.ClosingOn.ToString("O") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$desc", t.Description);
    }

    private static Tender MapTender(SqliteDataReader r) => new()
    {
        Id = r.GetString(0),
        TenderNumber = r.GetString(1),
        Title = r.GetString(2),
        Category = Enum.TryParse<ProcurementCategory>(r.GetString(3), out var c) ? c : ProcurementCategory.Services,
        Type = Enum.TryParse<TenderType>(r.GetString(4), out var ty) ? ty : TenderType.Open,
        Status = Enum.TryParse<TenderStatus>(r.GetString(5), out var s) ? s : TenderStatus.Draft,
        PublishedOn = r.IsDBNull(6) ? DateOnly.MinValue : DateOnly.TryParse(r.GetString(6), out var p) ? p : DateOnly.MinValue,
        ClosingOn = r.IsDBNull(7) ? DateOnly.MinValue : DateOnly.TryParse(r.GetString(7), out var cl) ? cl : DateOnly.MinValue,
        Description = r.GetString(8)
    };
}
