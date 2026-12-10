namespace HesabuDeskPro.Data.Repositories;

public sealed class SettingsRepository
{
    public string? GetString(string key) => Database.Instance.Read(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT value FROM school_settings WHERE key = $k;";
        cmd.Parameters.AddWithValue("$k", key);
        return cmd.ExecuteScalar() as string;
    });

    public void Set(string key, string value) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO school_settings(key, value) VALUES ($k, $v)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;
            """;
        cmd.Parameters.AddWithValue("$k", key);
        cmd.Parameters.AddWithValue("$v", value);
        cmd.ExecuteNonQuery();
    }
    );

    public decimal GetDecimal(string key, decimal fallback)
    {
        var raw = GetString(key);
        return decimal.TryParse(raw, System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : fallback;
    }

    public void SetDecimal(string key, decimal value) =>
        Set(key, value.ToString(System.Globalization.CultureInfo.InvariantCulture));
}
