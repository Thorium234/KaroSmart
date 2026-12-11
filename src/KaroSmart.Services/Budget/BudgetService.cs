using System.Globalization;
using KaroSmart.Core.Models;
using KaroSmart.Data;
using Microsoft.Data.Sqlite;
using BudgetModel = KaroSmart.Core.Models.Budget;

namespace KaroSmart.Services.Budget;

/// <summary>Per votehead/period budget allocation and actuals tracking (port of service/finance/BudgetService.java).</summary>
public sealed class BudgetService
{
    public void Allocate(string voteheadCode, string period, decimal allocated)
    {
        RoleGuard.RequireFinanceAdmin();
        if (allocated < 0m) throw new InvalidOperationException("Allocated amount cannot be negative.");
        Database.Instance.Write(conn =>
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO budgets(id, votehead_code, period, allocated, actual)
                VALUES ($id, $code, $period, $allocated, '0')
                ON CONFLICT(id) DO UPDATE SET allocated = excluded.allocated;
                """;
            cmd.Parameters.AddWithValue("$id", $"{voteheadCode}|{period}");
            cmd.Parameters.AddWithValue("$code", voteheadCode);
            cmd.Parameters.AddWithValue("$period", period);
            cmd.Parameters.AddWithValue("$allocated", allocated.ToString(CultureInfo.InvariantCulture));
            cmd.ExecuteNonQuery();
        });
    }

    public void RecordActual(string voteheadCode, string period, decimal actualDelta)
    {
        RoleGuard.RequireFinanceAdmin();
        Database.Instance.Write(conn =>
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO budgets(id, votehead_code, period, allocated, actual)
                VALUES ($id, $code, $period, '0', $actual)
                ON CONFLICT(id) DO UPDATE SET actual = CAST(actual AS REAL) + excluded.actual;
                """;
            cmd.Parameters.AddWithValue("$id", $"{voteheadCode}|{period}");
            cmd.Parameters.AddWithValue("$code", voteheadCode);
            cmd.Parameters.AddWithValue("$period", period);
            cmd.Parameters.AddWithValue("$actual", actualDelta.ToString(CultureInfo.InvariantCulture));
            cmd.ExecuteNonQuery();
        });
    }

    public List<BudgetModel> List() => Database.Instance.Read(conn =>
    {
        var list = new List<BudgetModel>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, votehead_code, period, allocated, actual FROM budgets ORDER BY period DESC, votehead_code;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new BudgetModel
            {
                Id = r.GetString(0),
                VoteheadCode = r.GetString(1),
                Period = r.GetString(2),
                Allocated = Convert.ToDecimal(r[3], CultureInfo.InvariantCulture),
                Actual = Convert.ToDecimal(r[4], CultureInfo.InvariantCulture)
            });
        return list;
    });

    public decimal Remaining(string voteheadCode, string period)
    {
        var row = List().FirstOrDefault(b => b.VoteheadCode == voteheadCode && b.Period == period);
        return row is null ? 0m : row.Allocated - row.Actual;
    }

    public bool IsOverBudget(string voteheadCode, string period) => Remaining(voteheadCode, period) < 0m;
}

public sealed class FiscalYearService
{
    public void Add(string label, DateOnly start, DateOnly end)
    {
        RoleGuard.RequireFinanceAdmin();
        if (end <= start) throw new InvalidOperationException("End date must be after the start date.");
        Database.Instance.Write(conn =>
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO fiscal_years(label, start_date, end_date, closed) VALUES ($label, $start, $end, 0);";
            cmd.Parameters.AddWithValue("$label", label);
            cmd.Parameters.AddWithValue("$start", start.ToString("O"));
            cmd.Parameters.AddWithValue("$end", end.ToString("O"));
            cmd.ExecuteNonQuery();
        });
    }

    public List<FiscalYear> List() => Database.Instance.Read(conn =>
    {
        var list = new List<FiscalYear>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, label, start_date, end_date, closed FROM fiscal_years ORDER BY start_date DESC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new FiscalYear
            {
                Id = r.GetInt32(0),
                Label = r.GetString(1),
                Start = DateOnly.TryParse(r.GetString(2), out var s) ? s : DateOnly.MinValue,
                End = DateOnly.TryParse(r.GetString(3), out var e) ? e : DateOnly.MinValue,
                Closed = r.GetInt32(4) != 0
            });
        return list;
    });

    public void Close(int id)
    {
        RoleGuard.RequireAdministrator();
        Database.Instance.Write(conn =>
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE fiscal_years SET closed = 1 WHERE id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.ExecuteNonQuery();
        });
    }
}
