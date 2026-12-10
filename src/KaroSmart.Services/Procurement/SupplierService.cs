using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;

namespace KaroSmart.Services.Procurement;

public sealed class SupplierService
{
    private readonly SupplierRepository _repo;
    private readonly AuditRepository _audit;

    public SupplierService(SupplierRepository repo, AuditRepository audit)
    {
        _repo = repo;
        _audit = audit;
    }

    public List<Supplier> List() => _repo.ListAll();

    public Supplier Add(Supplier supplier)
    {
        RoleGuard.RequireDataEntry();
        if (string.IsNullOrWhiteSpace(supplier.Name)) throw new InvalidOperationException("Supplier name is required.");
        supplier.Active = true;
        _repo.Upsert(supplier);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "SUPPLIER_CREATED", Detail = supplier.Name, Category = "PROCUREMENT" });
        return supplier;
    }

    public void Update(Supplier supplier)
    {
        RoleGuard.RequireDataEntry();
        _repo.Upsert(supplier);
    }

    public void Delete(string id)
    {
        RoleGuard.RequireFinanceAdmin();
        _repo.Delete(id);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "SUPPLIER_DELETED", Detail = id, Category = "PROCUREMENT" });
    }
}
