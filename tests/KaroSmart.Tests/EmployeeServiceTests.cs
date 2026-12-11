using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;
using KaroSmart.Services;
using KaroSmart.Services.Payroll;
using Xunit;

namespace KaroSmart.Tests;

public class EmployeeServiceTests : IDisposable
{
    private readonly string _dir;
    private readonly PayrollRepository _repo = new();
    private readonly EmployeeService _employees;

    public EmployeeServiceTests()
    {
        _dir = TestDb.NewTempDirectory();
        TestDb.Initialize(_dir);
        CurrentSession.SignIn("admin", "Admin", UserRole.Admin);
        _employees = new EmployeeService(_repo);
    }

    [Fact]
    public void AddAndListEmployee()
    {
        _employees.Add(new Employee { Number = "E-1", Name = "Jane Teacher", Designation = "Headteacher", BasicSalary = 80_000m });
        var list = _employees.List();
        Assert.Single(list);
        Assert.Equal("E-1", list[0].Number);
    }

    [Fact]
    public void DuplicateNumberRejected()
    {
        _employees.Add(new Employee { Number = "E-2", Name = "First" });
        Assert.Throws<InvalidOperationException>(() => _employees.Add(new Employee { Number = "E-2", Name = "Second" }));
    }

    public void Dispose()
    {
        CurrentSession.SignOut();
        TestDb.Cleanup(_dir);
    }
}
