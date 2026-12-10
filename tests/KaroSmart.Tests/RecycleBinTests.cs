using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;
using KaroSmart.Services;
using Xunit;

namespace KaroSmart.Tests;

public class RecycleBinTests : IDisposable
{
    private readonly string _dir;
    private readonly StudentRepository _students = new();
    private readonly RecycleBinRepository _bin = new();
    private readonly AuditRepository _audit = new();
    private readonly StudentService _studentSvc;
    private readonly RecycleBinService _binSvc;

    public RecycleBinTests()
    {
        _dir = TestDb.NewTempDirectory();
        TestDb.Initialize(_dir);
        CurrentSession.SignIn("admin", "Admin", UserRole.Admin);
        _studentSvc = new StudentService(_students, _audit);
        _binSvc = new RecycleBinService(_bin, _students, _audit);
    }

    [Fact]
    public void SoftDeleteThenRestoreRoundTrip()
    {
        var student = _studentSvc.Add(new Student { AdmissionNumber = "RB-001", FullName = "Recycle Mae", FormClass = "Form 2" });

        _binSvc.SoftDelete(student.Id);
        Assert.Empty(_students.ListAll());
        Assert.Single(_binSvc.List());

        var restored = _binSvc.Restore(_binSvc.List()[0].Id);
        Assert.Equal("RB-001", restored.AdmissionNumber);
        Assert.Equal("Form 2", restored.FormClass);
        Assert.Single(_students.ListAll());
    }

    [Fact]
    public void PurgeRequiresAdmin()
    {
        CurrentSession.SignIn("viewer", "Viewer", UserRole.Viewer);
        Assert.Throws<AuthorizationException>(() => _binSvc.Purge(1));
    }

    public void Dispose()
    {
        CurrentSession.SignOut();
        TestDb.Cleanup(_dir);
    }
}
