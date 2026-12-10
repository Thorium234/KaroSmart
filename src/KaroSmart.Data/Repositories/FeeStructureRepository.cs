using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class FeeStructureRepository
{
    public void Save(FeeStructure structure) => Database.Instance.Write(conn =>
    {
        using var main = conn.CreateCommand();
        main.CommandText = """
            INSERT INTO fee_structures(id, name, academic_year, term)
            VALUES ($id, $name, $year, $term)
            ON CONFLICT(id) DO UPDATE SET name = excluded.name,
                academic_year = excluded.academic_year, term = excluded.term;
            """;
        main.Parameters.AddWithValue("$id", structure.Id);
        main.Parameters.AddWithValue("$name", structure.Name);
        main.Parameters.AddWithValue("$year", structure.AcademicYear);
        main.Parameters.AddWithValue("$term", structure.Term.ToString());
        main.ExecuteNonQuery();

        using var del = conn.CreateCommand();
        del.CommandText = "DELETE FROM fee_structure_items WHERE structure_id = $s;";
        del.Parameters.AddWithValue("$s", structure.Id);
        del.ExecuteNonQuery();

        foreach (var item in structure.Items)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO fee_structure_items(id, structure_id, votehead_code, votehead_name, amount, target_term)
                VALUES ($id, $s, $code, $name, $amt, $term);
                """;
            cmd.Parameters.AddWithValue("$id", string.IsNullOrWhiteSpace(item.Id) ? Guid.NewGuid().ToString("N") : item.Id);
            cmd.Parameters.AddWithValue("$s", structure.Id);
            cmd.Parameters.AddWithValue("$code", item.VoteheadCode);
            cmd.Parameters.AddWithValue("$name", item.VoteheadName);
            cmd.Parameters.AddWithValue("$amt", Database.Decimal(item.Amount));
            cmd.Parameters.AddWithValue("$term", item.TargetTerm);
            cmd.ExecuteNonQuery();
        }
    });

    public List<FeeStructure> ListAll() => Database.Instance.Read(conn =>
    {
        var structures = new List<FeeStructure>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, name, academic_year, term FROM fee_structures ORDER BY academic_year DESC, name;";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            structures.Add(new FeeStructure
            {
                Id = reader.GetString(0),
                Name = reader.GetString(1),
                AcademicYear = reader.GetString(2),
                Term = Enum.TryParse<AcademicTerm>(reader.GetString(3), out var t) ? t : AcademicTerm.Term1
            });
        }

        foreach (var structure in structures)
        {
            using var items = conn.CreateCommand();
            items.CommandText = """
                SELECT id, votehead_code, votehead_name, amount, target_term
                FROM fee_structure_items WHERE structure_id = $s;
                """;
            items.Parameters.AddWithValue("$s", structure.Id);
            using var ir = items.ExecuteReader();
            while (ir.Read())
            {
                structure.Items.Add(new FeeStructureItem
                {
                    Id = ir.GetString(0),
                    VoteheadCode = ir.GetString(1),
                    VoteheadName = ir.GetString(2),
                    Amount = Database.ParseDecimal(ir[3]),
                    TargetTerm = ir.GetString(4)
                });
            }
        }
        return structures;
    });

    public bool Delete(string id) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM fee_structures WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        return cmd.ExecuteNonQuery() > 0;
    });
}
