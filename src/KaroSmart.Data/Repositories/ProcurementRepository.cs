using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class ProcurementRepository
{
    public void SaveRequest(ProcurementRequest req) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO procurement_requests(id, request_number, item_description, category, estimated_cost,
                requested_by, request_date, status, justification)
            VALUES ($id, $no, $desc, $cat, $cost, $by, $date, $status, $just)
            ON CONFLICT(id) DO UPDATE SET request_number=excluded.request_number, item_description=excluded.item_description,
                category=excluded.category, estimated_cost=excluded.estimated_cost, requested_by=excluded.requested_by,
                request_date=excluded.request_date, status=excluded.status, justification=excluded.justification;
            """;
        cmd.Parameters.AddWithValue("$id", req.Id);
        cmd.Parameters.AddWithValue("$no", req.RequestNumber);
        cmd.Parameters.AddWithValue("$desc", req.ItemDescription);
        cmd.Parameters.AddWithValue("$cat", req.Category.ToString());
        cmd.Parameters.AddWithValue("$cost", Database.Decimal(req.EstimatedCost));
        cmd.Parameters.AddWithValue("$by", req.RequestedBy);
        cmd.Parameters.AddWithValue("$date", req.RequestDate.ToString("O"));
        cmd.Parameters.AddWithValue("$status", req.Status.ToString());
        cmd.Parameters.AddWithValue("$just", req.Justification);
        cmd.ExecuteNonQuery();
    });

    public List<ProcurementRequest> ListRequests() => Database.Instance.Read(conn =>
    {
        var list = new List<ProcurementRequest>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, request_number, item_description, category, estimated_cost, requested_by, request_date, status, justification
            FROM procurement_requests ORDER BY rowid DESC;
            """;
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new ProcurementRequest
            {
                Id = r.GetString(0),
                RequestNumber = r.GetString(1),
                ItemDescription = r.GetString(2),
                Category = Enum.TryParse<ProcurementCategory>(r.GetString(3), out var c) ? c : ProcurementCategory.Supplies,
                EstimatedCost = Database.ParseDecimal(r[4]),
                RequestedBy = r.GetString(5),
                RequestDate = DateOnly.TryParse(r.GetString(6), out var d) ? d : DateOnly.FromDateTime(DateTime.Now),
                Status = Enum.TryParse<ProcurementRequestStatus>(r.GetString(7), out var s) ? s : ProcurementRequestStatus.Draft,
                Justification = r.GetString(8)
            });
        }
        return list;
    });

    public void RecordApproval(ApprovalRecord record) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO procurement_approvals(entity_type, entity_id, action, actor, role, decided_at, note)
            VALUES ($t, $id, $a, $actor, $role, $at, $note);
            """;
        cmd.Parameters.AddWithValue("$t", record.EntityType);
        cmd.Parameters.AddWithValue("$id", record.EntityId);
        cmd.Parameters.AddWithValue("$a", record.Action);
        cmd.Parameters.AddWithValue("$actor", record.Actor);
        cmd.Parameters.AddWithValue("$role", record.Role);
        cmd.Parameters.AddWithValue("$at", record.DecidedAt.ToString("O"));
        cmd.Parameters.AddWithValue("$note", record.Note);
        cmd.ExecuteNonQuery();
    });

    public long NextRequestNumber() => Database.Instance.Read(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(COUNT(1),0)+1 FROM procurement_requests;";
        return Convert.ToInt64(cmd.ExecuteScalar());
    });
}
