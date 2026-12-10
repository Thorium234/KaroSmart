using System.IO;
using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Data.Repositories;
using HesabuDeskPro.Services;
using Xunit;

namespace HesabuDeskPro.Tests;

public class BackupServiceTests : IDisposable
{
    private readonly string _dir;
    private readonly BackupService _backup;

    public BackupServiceTests()
    {
        _dir = TestDb.NewTempDirectory();
        TestDb.Initialize(_dir);
        CurrentSession.SignIn("admin", "Admin", UserRole.Admin);
        _backup = new BackupService(new AuditRepository());
    }

    [Fact]
    public void BackupCreatesValidSqliteFile()
    {
        var folder = Path.Combine(_dir, "backups");
        var path = _backup.Backup(folder);

        Assert.True(File.Exists(path));
        var header = File.ReadAllBytes(path)[..16];
        Assert.Equal("SQLite format 3"u8.ToArray(), header[..15]);
    }

    [Fact]
    public void RestoreRejectsNonSqliteFile()
    {
        var garbage = Path.Combine(_dir, "garbage.db");
        File.WriteAllText(garbage, "not a database");

        Assert.Throws<InvalidOperationException>(() => _backup.Restore(garbage));
    }

    public void Dispose()
    {
        CurrentSession.SignOut();
        TestDb.Cleanup(_dir);
    }
}
