using HesabuDeskPro.Core.Models;
using HesabuDeskPro.Data.Repositories;

namespace HesabuDeskPro.Services;

public sealed class AuditService
{
    private readonly AuditRepository _repo;

    public AuditService(AuditRepository repo) => _repo = repo;

    public void Log(string action, string detail, string category = "AUDIT") =>
        _repo.Log(new AuditEntry
        {
            Actor = CurrentSession.Username,
            Action = action,
            Detail = detail,
            Category = category
        });

    public List<AuditEntry> Recent(int limit = 200) => _repo.Recent(limit);
}
