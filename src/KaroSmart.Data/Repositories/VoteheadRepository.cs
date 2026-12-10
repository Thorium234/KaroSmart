using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class VoteheadRepository
{
    public void Upsert(Votehead v) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO voteheads(code, name, category, account_type)
            VALUES ($c, $n, $cat, $a)
            ON CONFLICT(code) DO UPDATE SET name = excluded.name,
                category = excluded.category, account_type = excluded.account_type;
            """;
        cmd.Parameters.AddWithValue("$c", v.Code);
        cmd.Parameters.AddWithValue("$n", v.Name);
        cmd.Parameters.AddWithValue("$cat", v.Category);
        cmd.Parameters.AddWithValue("$a", v.Account.ToString());
        cmd.ExecuteNonQuery();
    });

    public List<Votehead> ListAll() => Database.Instance.Read(conn =>
    {
        var list = new List<Votehead>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT code, name, category, account_type FROM voteheads ORDER BY code;";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Votehead
            {
                Code = reader.GetString(0),
                Name = reader.GetString(1),
                Category = reader.GetString(2),
                Account = Enum.TryParse<AccountType>(reader.GetString(3), out var a) ? a : AccountType.CashAtBank
            });
        }
        return list;
    });

    public Votehead? Find(string code) => Database.Instance.Read(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT code, name, category, account_type FROM voteheads WHERE code = $c;";
        cmd.Parameters.AddWithValue("$c", code);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? new Votehead
        {
            Code = reader.GetString(0),
            Name = reader.GetString(1),
            Category = reader.GetString(2),
            Account = Enum.TryParse<AccountType>(reader.GetString(3), out var a) ? a : AccountType.CashAtBank
        } : null;
    });
}
