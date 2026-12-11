using System.Text.Json;
using KaroSmart.Core.Models;
using Microsoft.Data.Sqlite;

namespace KaroSmart.Data.Repositories;

public sealed class PayrollRepository
{
    public void UpsertEmployee(Employee e) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO employees(id, number, name, designation, basic_salary, active)
            VALUES ($id, $num, $name, $role, $salary, $active)
            ON CONFLICT(id) DO UPDATE SET number = excluded.number, name = excluded.name,
                designation = excluded.designation, basic_salary = excluded.basic_salary, active = excluded.active;
            """;
        cmd.Parameters.AddWithValue("$id", e.Id);
        cmd.Parameters.AddWithValue("$num", e.Number);
        cmd.Parameters.AddWithValue("$name", e.Name);
        cmd.Parameters.AddWithValue("$role", e.Designation);
        cmd.Parameters.AddWithValue("$salary", Database.Decimal(e.BasicSalary));
        cmd.Parameters.AddWithValue("$active", e.Active ? 1 : 0);
        cmd.ExecuteNonQuery();
    });

    public bool DeleteEmployee(string id) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM employees WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        return cmd.ExecuteNonQuery() > 0;
    });

    public List<Employee> ListEmployees() => Database.Instance.Read(conn =>
    {
        var list = new List<Employee>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, number, name, designation, basic_salary, active FROM employees ORDER BY number;";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Employee
            {
                Id = reader.GetString(0),
                Number = reader.GetString(1),
                Name = reader.GetString(2),
                Designation = reader.GetString(3),
                BasicSalary = Database.ParseDecimal(reader[4]),
                Active = reader.GetInt32(5) != 0
            });
        }
        return list;
    });

    public void SaveRun(PayrollRun run) => Database.Instance.Write(conn =>
    {
        using var deleteItems = conn.CreateCommand();
        deleteItems.CommandText = "DELETE FROM payroll_items WHERE run_id = $r;";
        deleteItems.Parameters.AddWithValue("$r", run.Id);
        deleteItems.ExecuteNonQuery();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO payroll_runs(id, month, year, status, gross, total_paye, total_nssf, total_shif, total_ahl, net, posted_by, posted_at)
            VALUES ($id, $m, $y, $status, $gross, $paye, $nssf, $shif, $ahl, $net, $by, $at)
            ON CONFLICT(id) DO UPDATE SET status = excluded.status, gross = excluded.gross,
                total_paye = excluded.total_paye, total_nssf = excluded.total_nssf, total_shif = excluded.total_shif,
                total_ahl = excluded.total_ahl, net = excluded.net, posted_by = excluded.posted_by, posted_at = excluded.posted_at;
            """;
        cmd.Parameters.AddWithValue("$id", run.Id);
        cmd.Parameters.AddWithValue("$m", run.Month);
        cmd.Parameters.AddWithValue("$y", run.Year);
        cmd.Parameters.AddWithValue("$status", run.Status);
        cmd.Parameters.AddWithValue("$gross", Database.Decimal(run.Gross));
        cmd.Parameters.AddWithValue("$paye", Database.Decimal(run.TotalPaye));
        cmd.Parameters.AddWithValue("$nssf", Database.Decimal(run.TotalNssf));
        cmd.Parameters.AddWithValue("$shif", Database.Decimal(run.TotalShif));
        cmd.Parameters.AddWithValue("$ahl", Database.Decimal(run.TotalAhl));
        cmd.Parameters.AddWithValue("$net", Database.Decimal(run.Net));
        cmd.Parameters.AddWithValue("$by", (object?)run.PostedBy ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$at", (object?)run.PostedAt?.ToString("O") ?? DBNull.Value);
        cmd.ExecuteNonQuery();

        foreach (var item in run.Items)
        {
            using var itemCmd = conn.CreateCommand();
            itemCmd.CommandText = """
                INSERT INTO payroll_items(run_id, employee_id, employee_number, name, gross, paye, nssf_employee, shif, ahl_employee, net)
                VALUES ($r, $eid, $num, $name, $gross, $paye, $nssf, $shif, $ahl, $net);
                """;
            itemCmd.Parameters.AddWithValue("$r", run.Id);
            itemCmd.Parameters.AddWithValue("$eid", item.EmployeeId);
            itemCmd.Parameters.AddWithValue("$num", item.EmployeeNumber);
            itemCmd.Parameters.AddWithValue("$name", item.Name);
            itemCmd.Parameters.AddWithValue("$gross", Database.Decimal(item.Gross));
            itemCmd.Parameters.AddWithValue("$paye", Database.Decimal(item.Paye));
            itemCmd.Parameters.AddWithValue("$nssf", Database.Decimal(item.NssfEmployee));
            itemCmd.Parameters.AddWithValue("$shif", Database.Decimal(item.Shif));
            itemCmd.Parameters.AddWithValue("$ahl", Database.Decimal(item.AhlEmployee));
            itemCmd.Parameters.AddWithValue("$net", Database.Decimal(item.Net));
            itemCmd.ExecuteNonQuery();
        }
    });

    public PayrollRun? GetRun(string id) => Database.Instance.Read(conn =>
    {
        PayrollRun? run = null;
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, month, year, status, gross, total_paye, total_nssf, total_shif, total_ahl, net, posted_by, posted_at " +
                          "FROM payroll_runs WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using (var runReader = cmd.ExecuteReader())
        {
            if (runReader.Read())
            {
                run = new PayrollRun
                {
                    Id = runReader.GetString(0),
                    Month = runReader.GetInt32(1),
                    Year = runReader.GetInt32(2),
                    Status = runReader.GetString(3),
                    Gross = Database.ParseDecimal(runReader[4]),
                    TotalPaye = Database.ParseDecimal(runReader[5]),
                    TotalNssf = Database.ParseDecimal(runReader[6]),
                    TotalShif = Database.ParseDecimal(runReader[7]),
                    TotalAhl = Database.ParseDecimal(runReader[8]),
                    Net = Database.ParseDecimal(runReader[9]),
                    PostedBy = runReader.IsDBNull(10) ? null : runReader.GetString(10),
                    PostedAt = runReader.IsDBNull(11) ? null : DateTimeOffset.TryParse(runReader.GetString(11), out var dt) ? dt : null
                };
            }
        }
        if (run is null) return null;

        using var items = conn.CreateCommand();
        items.CommandText = "SELECT employee_id, employee_number, name, gross, paye, nssf_employee, shif, ahl_employee, net " +
                            "FROM payroll_items WHERE run_id = $r;";
        items.Parameters.AddWithValue("$r", id);
        using var reader = items.ExecuteReader();
        while (reader.Read())
        {
            run.Items.Add(new PayrollItem
            {
                EmployeeId = reader.GetString(0),
                EmployeeNumber = reader.GetString(1),
                Name = reader.GetString(2),
                Gross = Database.ParseDecimal(reader[3]),
                Paye = Database.ParseDecimal(reader[4]),
                NssfEmployee = Database.ParseDecimal(reader[5]),
                Shif = Database.ParseDecimal(reader[6]),
                AhlEmployee = Database.ParseDecimal(reader[7]),
                Net = Database.ParseDecimal(reader[8])
            });
        }
        return run;
    });

    public List<PayrollRun> ListRuns() => Database.Instance.Read(conn =>
    {
        var list = new List<PayrollRun>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, month, year, status, gross, total_paye, total_nssf, total_shif, total_ahl, net, posted_by, posted_at " +
                          "FROM payroll_runs ORDER BY year DESC, month DESC;";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new PayrollRun
            {
                Id = reader.GetString(0),
                Month = reader.GetInt32(1),
                Year = reader.GetInt32(2),
                Status = reader.GetString(3),
                Gross = Database.ParseDecimal(reader[4]),
                TotalPaye = Database.ParseDecimal(reader[5]),
                TotalNssf = Database.ParseDecimal(reader[6]),
                TotalShif = Database.ParseDecimal(reader[7]),
                TotalAhl = Database.ParseDecimal(reader[8]),
                Net = Database.ParseDecimal(reader[9]),
                PostedBy = reader.IsDBNull(10) ? null : reader.GetString(10),
                PostedAt = reader.IsDBNull(11) ? null : DateTimeOffset.TryParse(reader.GetString(11), out var dt) ? dt : null
            });
        }
        return list;
    });

    public void SaveConfigJson(string json) => Database.Instance.Write(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO statutory_config(id, label, config_json) VALUES (1, 'current', $j)
            ON CONFLICT(id) DO UPDATE SET config_json = excluded.config_json;
            """;
        cmd.Parameters.AddWithValue("$j", json);
        cmd.ExecuteNonQuery();
    });

    public string? LoadConfigJson() => Database.Instance.Read(conn =>
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT config_json FROM statutory_config WHERE id = 1;";
        return cmd.ExecuteScalar() as string;
    });

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };
}
