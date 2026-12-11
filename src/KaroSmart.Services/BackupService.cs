using System.IO;
using System.Text;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Services;

public sealed class BackupService
{
    private readonly AuditRepository _audit;

    public BackupService(AuditRepository audit) => _audit = audit;

    public string Backup(string folder)
    {
        RoleGuard.RequireFinanceAdmin();
        Directory.CreateDirectory(folder);
        var fileName = $"karosmart-backup-{DateTime.Now:yyyyMMdd-HHmmss}.db";
        var path = Path.Combine(folder, fileName);
        Data.Database.Instance.BackupTo(path);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "BACKUP_CREATED", Detail = path, Category = "SYSTEM" });
        return path;
    }

    public void Restore(string backupFilePath)
    {
        RoleGuard.RequireAdministrator();
        if (!File.Exists(backupFilePath)) throw new FileNotFoundException("Backup file not found.", backupFilePath);
        if (!HasSqliteHeader(backupFilePath)) throw new InvalidOperationException("File is not a valid SQLite database backup.");
        var result = CheckIntegrity(backupFilePath);
        if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Backup failed integrity check: {result}");

        Data.Database.Instance.ReplaceDatabaseFile(backupFilePath);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "BACKUP_RESTORED", Detail = backupFilePath, Category = "SYSTEM" });
    }

    private static bool HasSqliteHeader(string path)
    {
        Span<byte> header = stackalloc byte[16];
        using var stream = File.OpenRead(path);
        var read = stream.Read(header);
        return read == 16 && Encoding.ASCII.GetString(header[..15]) == "SQLite format 3";
    }

    private static string CheckIntegrity(string path)
    {
        var cs = new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadOnly }.ToString();
        using var conn = new SqliteConnection(cs);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA integrity_check;";
        return cmd.ExecuteScalar()?.ToString() ?? "no result";
    }
}
