using System.IO;
using KaroSmart.Data.Repositories;

namespace KaroSmart.Services.Sync;

/// <summary>
/// Local snapshot sync: encrypted-at-rest backup file plus a manifest next to it.
/// The remote provider (cloud/central DB) remains a documented deferred module.
/// </summary>
public sealed class SnapshotSyncService
{
    private readonly BackupService _backup;
    private readonly SettingsRepository _settings;

    public SnapshotSyncService(BackupService backup, SettingsRepository settings)
    {
        _backup = backup;
        _settings = settings;
    }

    public string Status =>
        string.IsNullOrWhiteSpace(_settings.GetString("sync.remote_url"))
            ? "Local snapshots only; no remote datasource configured."
            : "Remote endpoint configured; provider transport is disabled (see docs/PORTING_NOTES.md).";

    public string ExportSnapshot(string folder)
    {
        var dbPath = _backup.Backup(folder);
        var manifest = Path.Combine(Path.GetDirectoryName(dbPath)!,
            Path.GetFileNameWithoutExtension(dbPath) + ".manifest.txt");
        File.WriteAllLines(manifest, new[]
        {
            $"KaroSmart snapshot",
            $"created={DateTimeOffset.UtcNow:O}",
            $"database={Path.GetFileName(dbPath)}",
            "transport=local"
        });
        return dbPath;
    }

    public void ImportSnapshot(string backupFilePath) => _backup.Restore(backupFilePath);
}
