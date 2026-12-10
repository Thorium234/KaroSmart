using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;

namespace KaroSmart.Services.Procurement;

/// <summary>
/// Procurement request workflow: Draft -> Submitted -> Approved/Rejected.
/// Port of service/procurement/ProcurementService.java validation and approval trail.
/// </summary>
public sealed class ProcurementService
{
    private readonly ProcurementRepository _repo;
    private readonly AuditRepository _audit;

    public ProcurementService(ProcurementRepository repo, AuditRepository audit)
    {
        _repo = repo;
        _audit = audit;
    }

    public List<ProcurementRequest> List() => _repo.ListRequests();

    public List<string> CreateRequest(ProcurementRequest request)
    {
        RoleGuard.RequireDataEntry();
        var errors = Validate(request);
        if (errors.Count > 0) return errors;

        var year = DateTime.Now.Year;
        var seq = _repo.NextRequestNumber();
        request.RequestNumber = $"PR-{year}-{seq:D4}";
        request.RequestDate = DateOnly.FromDateTime(DateTime.Now);
        request.Status = ProcurementRequestStatus.Draft;
        _repo.SaveRequest(request);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "PR_CREATED", Detail = request.RequestNumber, Category = "PROCUREMENT" });
        return errors;
    }

    public void Submit(string requestId)
    {
        RoleGuard.RequireDataEntry();
        var request = Find(requestId);
        if (request.Status != ProcurementRequestStatus.Draft)
            throw new InvalidOperationException("Only draft requests can be submitted.");
        request.Status = ProcurementRequestStatus.Submitted;
        _repo.SaveRequest(request);
        Record(request, "SUBMIT");
    }

    public void Approve(string requestId)
    {
        RoleGuard.RequireFinanceAdmin();
        var request = Find(requestId);
        if (request.Status != ProcurementRequestStatus.Submitted)
            throw new InvalidOperationException("Only submitted requests can be approved.");
        request.Status = ProcurementRequestStatus.Approved;
        _repo.SaveRequest(request);
        Record(request, "APPROVE");
    }

    public void Reject(string requestId, string note)
    {
        RoleGuard.RequireFinanceAdmin();
        var request = Find(requestId);
        if (request.Status is ProcurementRequestStatus.Approved or ProcurementRequestStatus.Converted)
            throw new InvalidOperationException("Approved requests cannot be rejected.");
        request.Status = ProcurementRequestStatus.Rejected;
        request.Justification = note;
        _repo.SaveRequest(request);
        Record(request, "REJECT");
    }

    private ProcurementRequest Find(string id) =>
        _repo.ListRequests().FirstOrDefault(r => r.Id == id) ??
        throw new InvalidOperationException("Procurement request not found.");

    private static List<string> Validate(ProcurementRequest request)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(request.ItemDescription)) errors.Add("Item description is required.");
        if (request.EstimatedCost <= 0m) errors.Add("Estimated cost must be greater than zero.");
        if (string.IsNullOrWhiteSpace(request.RequestedBy)) errors.Add("Requested by is required.");
        return errors;
    }

    private void Record(ProcurementRequest request, string action)
    {
        _repo.RecordApproval(new ApprovalRecord
        {
            EntityType = "ProcurementRequest",
            EntityId = request.Id,
            Action = action,
            Actor = CurrentSession.Username,
            Role = UserRoles.Canonical(CurrentSession.Role),
            Note = request.Justification
        });
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = $"PR_{action}", Detail = request.RequestNumber, Category = "PROCUREMENT" });
    }
}
