using System.Text;
using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;
using HesabuDeskPro.Data.Repositories;

namespace HesabuDeskPro.Services;

public sealed class ReportRow
{
    public string Account { get; set; } = "";
    public string Votehead { get; set; } = "";
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public decimal Balance => Debit - Credit;
}

public sealed class ReportService
{
    private readonly LedgerRepository _ledger;
    private readonly StudentRepository _students;

    public ReportService(LedgerRepository ledger, StudentRepository students)
    {
        _ledger = ledger;
        _students = students;
    }

    public List<ReportRow> TrialBalance()
    {
        var rows = _ledger.Recent(50_000);
        return rows
            .GroupBy(e => (e.AccountType.ToString(), e.VoteheadCode))
            .Select(g => new ReportRow
            {
                Account = g.Key.Item1,
                Votehead = g.Key.VoteheadCode,
                Debit = g.Sum(x => x.Debit),
                Credit = g.Sum(x => x.Credit)
            })
            .OrderBy(r => r.Account).ThenBy(r => r.Votehead)
            .ToList();
    }

    public List<ReportRow> Cashbook(int limit = 500)
    {
        var cashAccounts = new[] { AccountType.CashAtBank, AccountType.BankTuition, AccountType.BankBoarding, AccountType.BankInfrastructure };
        return _ledger.Recent(limit)
            .Where(e => cashAccounts.Contains(e.AccountType))
            .Select(e => new ReportRow
            {
                Account = e.AccountType.ToString(),
                Votehead = $"{e.Reference} {e.Description}",
                Debit = e.Debit,
                Credit = e.Credit
            })
            .ToList();
    }

    public List<Student> StudentBalances() => _students.ListAll();

    public static string ToCsv(IEnumerable<string> headers, IEnumerable<IEnumerable<object?>> rows)
    {
        var sb = new StringBuilder();
        sb.Append('\uFEFF');
        sb.AppendLine(string.Join(",", headers.Select(Escape)));
        foreach (var row in rows)
            sb.AppendLine(string.Join(",", row.Select(c => Escape(c?.ToString() ?? ""))));
        return sb.ToString();
    }

    private static string Escape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
