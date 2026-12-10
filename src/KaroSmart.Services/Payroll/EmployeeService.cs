using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;

namespace KaroSmart.Services.Payroll;

/// <summary>Employee master data CRUD layered over the payroll repository.</summary>
public sealed class EmployeeService
{
    private readonly PayrollRepository _repo;

    public EmployeeService(PayrollRepository repo) => _repo = repo;

    public List<Employee> List() => _repo.ListEmployees();

    public Employee Add(Employee employee)
    {
        RoleGuard.RequireDataEntry();
        if (string.IsNullOrWhiteSpace(employee.Name)) throw new InvalidOperationException("Employee name is required.");
        if (string.IsNullOrWhiteSpace(employee.Number)) throw new InvalidOperationException("Employee number is required.");
        if (List().Any(e => e.Number.Equals(employee.Number, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Employee number already exists.");
        if (employee.BasicSalary < 0m) throw new InvalidOperationException("Basic salary cannot be negative.");
        _repo.UpsertEmployee(employee);
        return employee;
    }

    public void Update(Employee employee)
    {
        RoleGuard.RequireDataEntry();
        _repo.UpsertEmployee(employee);
    }

    public void Delete(string id)
    {
        RoleGuard.RequireFinanceAdmin();
        _repo.DeleteEmployee(id);
    }
}
