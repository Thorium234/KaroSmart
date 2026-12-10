using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;
using Microsoft.Data.Sqlite;

namespace HesabuDeskPro.Data.Repositories;

public sealed class UserAccountRepository
{
    public bool HasAccounts() => Database.Instance.Read(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM user_accounts;";
        return Convert.ToInt64(cmd.ExecuteScalar()) > 0;
    });

    public UserAccount? FindByUsername(string username)
    {
        return Database.Instance.Read(conn =>
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT id, username, display_name, role, salt, password_hash, iterations, " +
                               "disabled, failed_attempts, locked_until, last_login_at " +
                               "FROM user_accounts WHERE username = $u;";
            cmd.Parameters.AddWithValue("$u", username);
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        });
    }

    public bool CreateInitialAdministrator(string username, string displayName, UserRole role,
        byte[] salt, byte[] hash, int iterations)
    {
        return Database.Instance.Write(conn =>
        {
            if (HasAccounts(conn)) return false;
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO user_accounts(username, display_name, role, salt, password_hash, iterations)
                VALUES ($u, $d, $r, $s, $h, $i);
                """;
            BindUser(cmd, username, displayName, role, salt, hash, iterations);
            return cmd.ExecuteNonQuery() > 0;
        });
    }

    public bool CreateUser(string username, string displayName, UserRole role,
        byte[] salt, byte[] hash, int iterations)
    {
        return Database.Instance.Write(conn =>
        {
            using var exists = conn.CreateCommand();
            exists.CommandText = "SELECT 1 FROM user_accounts WHERE username = $u;";
            exists.Parameters.AddWithValue("$u", username);
            if (exists.ExecuteScalar() is not null) return false;

            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO user_accounts(username, display_name, role, salt, password_hash, iterations)
                VALUES ($u, $d, $r, $s, $h, $i);
                """;
            BindUser(cmd, username, displayName, role, salt, hash, iterations);
            return cmd.ExecuteNonQuery() > 0;
        });
    }

    public List<UserAccount> ListAll() => Database.Instance.Read(conn =>
    {
        var list = new List<UserAccount>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, username, display_name, role, salt, password_hash, iterations, " +
                          "disabled, failed_attempts, locked_until, last_login_at FROM user_accounts ORDER BY username;";
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) list.Add(Map(reader));
        return list;
    });

    public bool SetDisabled(string username, bool disabled) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE user_accounts SET disabled = $d WHERE username = $u;";
        cmd.Parameters.AddWithValue("$d", disabled ? 1 : 0);
        cmd.Parameters.AddWithValue("$u", username);
        return cmd.ExecuteNonQuery() > 0;
    });

    public bool Delete(string username) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM user_accounts WHERE username = $u;";
        cmd.Parameters.AddWithValue("$u", username);
        return cmd.ExecuteNonQuery() > 0;
    });

    public bool UpdatePassword(string username, byte[] salt, byte[] hash, int iterations) =>
        Database.Instance.Write(conn =>
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE user_accounts SET salt = $s, password_hash = $h, iterations = $i WHERE username = $u;";
            cmd.Parameters.AddWithValue("$s", salt);
            cmd.Parameters.AddWithValue("$h", hash);
            cmd.Parameters.AddWithValue("$i", iterations);
            cmd.Parameters.AddWithValue("$u", username);
            return cmd.ExecuteNonQuery() > 0;
        });

    public void RecordFailure(string username, int maxAttempts, string lockoutIso)
    {
        Database.Instance.Write(conn =>
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE user_accounts
                SET failed_attempts = failed_attempts + 1,
                    locked_until = CASE WHEN failed_attempts + 1 >= $max THEN $lock ELSE locked_until END
                WHERE username = $u;
                """;
            cmd.Parameters.AddWithValue("$max", maxAttempts);
            cmd.Parameters.AddWithValue("$lock", lockoutIso);
            cmd.Parameters.AddWithValue("$u", username);
            cmd.ExecuteNonQuery();
            return true;
        });
    }

    public void RecordSuccess(string username)
    {
        Database.Instance.Write(conn =>
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE user_accounts SET failed_attempts = 0, locked_until = NULL, last_login_at = $t WHERE username = $u;";
            cmd.Parameters.AddWithValue("$t", DateTimeOffset.UtcNow.ToString("O"));
            cmd.Parameters.AddWithValue("$u", username);
            cmd.ExecuteNonQuery();
            return true;
        });
    }

    public int CountActiveAdmins() => Database.Instance.Read(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM user_accounts WHERE role = 'Admin' AND disabled = 0;";
        return Convert.ToInt32(cmd.ExecuteScalar());
    });

    private static bool HasAccounts(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM user_accounts;";
        return Convert.ToInt64(cmd.ExecuteScalar()) > 0;
    }

    private static void BindUser(SqliteCommand cmd, string username, string displayName, UserRole role,
        byte[] salt, byte[] hash, int iterations)
    {
        cmd.Parameters.AddWithValue("$u", username);
        cmd.Parameters.AddWithValue("$d", displayName);
        cmd.Parameters.AddWithValue("$r", role.ToString());
        cmd.Parameters.AddWithValue("$s", salt);
        cmd.Parameters.AddWithValue("$h", hash);
        cmd.Parameters.AddWithValue("$i", iterations);
    }

    private static UserAccount Map(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        Username = reader.GetString(1),
        DisplayName = reader.GetString(2),
        Role = UserRoles.Parse(reader.GetString(3)),
        Salt = reader.IsDBNull(4) ? Array.Empty<byte>() : (byte[])reader[4],
        PasswordHash = reader.IsDBNull(5) ? Array.Empty<byte>() : (byte[])reader[5],
        Iterations = reader.GetInt32(6),
        Disabled = reader.GetInt32(7) != 0,
        FailedAttempts = reader.GetInt32(8),
        LockedUntil = reader.IsDBNull(9) ? null : reader.GetString(9),
        LastLoginAt = reader.IsDBNull(10) ? null : DateTimeOffset.TryParse(reader.GetString(10), out var dt) ? dt : null
    };
}
