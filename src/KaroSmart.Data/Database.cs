using System.Data.Common;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using KaroSmart.Core.Security;
using KaroSmart.Data.Migrations;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data;

/// <summary>
/// SQLite connection owner and schema migrator.
/// Ported from repository/Database.java: WAL mode, foreign keys on, busy timeout,
/// checkpoint before file copies, versioned migration history with checksums.
/// </summary>
public sealed class Database
{
    private static readonly object SyncRoot = new();
    private static Database? _instance;

    private readonly string _dataDir;
    private SqliteConnection? _connection;

    public string DatabasePath { get; }
    public string DataDirectory => _dataDir;

    private Database(string dataDir)
    {
        _dataDir = dataDir;
        Directory.CreateDirectory(_dataDir);
        DatabasePath = Path.Combine(_dataDir, "karosmart.db");
    }

    public static Database Instance => _instance ?? throw new InvalidOperationException("Call Database.Configure first.");

    public static void Configure(string? dataDir = null)
    {
        lock (SyncRoot)
        {
            var dir = ResolveDataDirectory(dataDir);
            _instance = new Database(dir);
            _instance.Initialize();
            IntegrityKey.Configure(() => _instance.ReadOrCreateKeyFile("integrity.key"));
            CredentialCrypto.Configure(
                Environment.GetEnvironmentVariable("KAROSMART_MASTER_KEY"),
                () => _instance.ReadOrCreateKeyFile("credential.key"));
        }
    }

    private static string ResolveDataDirectory(string? explicitDir)
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("KAROSMART_DATA_DIR")))
            return Environment.GetEnvironmentVariable("KAROSMART_DATA_DIR")!;
        if (!string.IsNullOrWhiteSpace(explicitDir))
            return Path.GetFullPath(explicitDir);

        if (OperatingSystem.IsWindows())
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "KaroSmart", "database");
        }
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var xdg = Path.Combine(home, ".local", "share", "karosmart");
        return Directory.Exists(xdg) ? xdg : Path.Combine(home, ".karosmart");
    }

    public SqliteConnection GetConnection()
    {
        lock (SyncRoot)
        {
            if (_connection is null || _connection.State == System.Data.ConnectionState.Closed)
            {
                var cs = new SqliteConnectionStringBuilder
                {
                    DataSource = DatabasePath,
                    Mode = SqliteOpenMode.ReadWriteCreate,
                    Pooling = false
                }.ToString();
                _connection = new SqliteConnection(cs);
                _connection.Open();
                ApplyPragmas(_connection);
            }
            return _connection;
        }
    }

    private static void ApplyPragmas(SqliteConnection conn)
    {
        Execute(conn, "PRAGMA foreign_keys=ON;");
        Execute(conn, "PRAGMA journal_mode=WAL;");
        Execute(conn, "PRAGMA busy_timeout=5000;");
        Execute(conn, "PRAGMA synchronous=NORMAL;");
    }

    public T Read<T>(Func<SqliteConnection, T> action)
    {
        lock (SyncRoot)
        {
            return action(GetConnection());
        }
    }

    public void Write(Action<SqliteConnection> action)
    {
        lock (SyncRoot)
        {
            var conn = GetConnection();
            using var tx = conn.BeginTransaction();
            try
            {
                action(conn);
                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }
    }

    public T Write<T>(Func<SqliteConnection, T> action)
    {
        lock (SyncRoot)
        {
            var conn = GetConnection();
            using var tx = conn.BeginTransaction();
            try
            {
                var result = action(conn);
                tx.Commit();
                return result;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }
    }

    private static void Execute(SqliteConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    public void CheckpointWal()
    {
        lock (SyncRoot)
        {
            if (_connection is not null) Execute(_connection, "PRAGMA wal_checkpoint(TRUNCATE);");
        }
    }

    public string IntegrityCheck()
    {
        return Read(conn =>
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA integrity_check;";
            return cmd.ExecuteScalar()?.ToString() ?? "no result";
        });
    }

    public void BackupTo(string targetPath)
    {
        lock (SyncRoot)
        {
            var conn = GetConnection();
            using var chk = conn.CreateCommand();
            chk.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
            chk.ExecuteNonQuery();

            if (File.Exists(targetPath)) File.Delete(targetPath);
            using var cmd = conn.CreateCommand();
            // VACUUM INTO does not accept a bound parameter for the filename.
            cmd.CommandText = $"VACUUM INTO '{targetPath.Replace("'", "''")}'";
            cmd.ExecuteNonQuery();
        }
    }

    public void ReplaceDatabaseFile(string sourcePath)
    {
        lock (SyncRoot)
        {
            Close();
            foreach (var suffix in new[] { "-wal", "-shm" })
            {
                var sidecar = DatabasePath + suffix;
                if (File.Exists(sidecar)) File.Delete(sidecar);
            }
            File.Copy(sourcePath, DatabasePath, overwrite: true);
        }
    }

    public void Close()
    {
        lock (SyncRoot)
        {
            try { _connection?.Close(); }
            finally { _connection?.Dispose(); _connection = null; }
        }
    }

    private string ReadOrCreateKeyFile(string fileName)
    {
        var path = Path.Combine(_dataDir, fileName);
        if (File.Exists(path))
        {
            var existing = File.ReadAllText(path).Trim();
            if (!string.IsNullOrWhiteSpace(existing)) return existing;
        }
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        File.WriteAllText(path, key);
        return key;
    }

    private void Initialize()
    {
        Read(conn =>
        {
            SchemaMigrations.EnsureSchema(conn);
            return true;
        });
    }

    internal static string Decimal(decimal value) =>
        value.ToString(CultureInfo.InvariantCulture);

    internal static decimal ParseDecimal(object? value)
    {
        if (value is null || value == DBNull.Value) return 0m;
        var text = value.ToString();
        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : 0m;
    }
}
