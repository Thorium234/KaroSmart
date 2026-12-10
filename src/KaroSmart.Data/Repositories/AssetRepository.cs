using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class AssetRepository
{
    public void Upsert(FixedAsset asset) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO fixed_assets(id, asset_tag, name, category, acquisition_date, cost,
                useful_life_years, salvage_value, location, status)
            VALUES ($id, $tag, $name, $cat, $date, $cost, $life, $salv, $loc, $status)
            ON CONFLICT(id) DO UPDATE SET asset_tag=excluded.asset_tag, name=excluded.name, category=excluded.category,
                acquisition_date=excluded.acquisition_date, cost=excluded.cost, useful_life_years=excluded.useful_life_years,
                salvage_value=excluded.salvage_value, location=excluded.location, status=excluded.status;
            """;
        cmd.Parameters.AddWithValue("$id", asset.Id);
        cmd.Parameters.AddWithValue("$tag", asset.AssetTag);
        cmd.Parameters.AddWithValue("$name", asset.Name);
        cmd.Parameters.AddWithValue("$cat", asset.Category);
        cmd.Parameters.AddWithValue("$date", (object?)asset.AcquisitionDate.ToString("O") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$cost", Database.Decimal(asset.Cost));
        cmd.Parameters.AddWithValue("$life", asset.UsefulLifeYears);
        cmd.Parameters.AddWithValue("$salv", Database.Decimal(asset.SalvageValue));
        cmd.Parameters.AddWithValue("$loc", asset.Location);
        cmd.Parameters.AddWithValue("$status", asset.Status);
        cmd.ExecuteNonQuery();
    });

    public List<FixedAsset> ListAll() => Database.Instance.Read(conn =>
    {
        var list = new List<FixedAsset>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, asset_tag, name, category, acquisition_date, cost, useful_life_years, salvage_value, location, status
            FROM fixed_assets ORDER BY asset_tag;
            """;
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new FixedAsset
            {
                Id = r.GetString(0),
                AssetTag = r.GetString(1),
                Name = r.GetString(2),
                Category = r.GetString(3),
                AcquisitionDate = r.IsDBNull(4) ? DateOnly.MinValue : DateOnly.TryParse(r.GetString(4), out var d) ? d : DateOnly.MinValue,
                Cost = Database.ParseDecimal(r[5]),
                UsefulLifeYears = r.GetInt32(6),
                SalvageValue = Database.ParseDecimal(r[7]),
                Location = r.GetString(8),
                Status = r.GetString(9)
            });
        return list;
    });

    public bool Delete(string id) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM fixed_assets WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        return cmd.ExecuteNonQuery() > 0;
    });
}
