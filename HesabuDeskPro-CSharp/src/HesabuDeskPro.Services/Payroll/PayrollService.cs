using System.Text.Json;
using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;
using HesabuDeskPro.Core.Money;
using HesabuDeskPro.Data.Repositories;
using HesabuDeskPro.Services.Accounting;

namespace HesabuDeskPro.Services.Payroll;

public sealed class PayrollService
{
    private readonly PayrollRepository _repo;
    private readonly DoubleEntryEngine _engine;
    private readonly AuditRepository _audit;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public PayrollService(PayrollRepository repo, DoubleEntryEngine engine, AuditRepository audit)
    {
        _repo = repo;
        _engine = engine;
        _audit = audit;
    }

    public StatutoryConfig LoadConfig()
    {
        var json = _repo.LoadConfigJson();
        if (string.IsNullOrWhiteSpace(json)) return StatutoryConfig.Default();
        try { return JsonSerializer.Deserialize<StatutoryConfig>(json, JsonOptions) ?? StatutoryConfig.Default(); }
        catch (JsonException) { return StatutoryConfig.Default(); }
    }

    public void SaveConfig(StatutoryConfig config)
    {
        RoleGuard.RequireFinanceAdmin();
        _repo.SaveConfigJson(JsonSerializer.Serialize(config));
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "STATUTORY_CONFIG_UPDATED", Detail = config.Label, Category = "PAYROLL" });
    }

    public List<Employee> ListEmployees() => _repo.ListEmployees();

    public void UpsertEmployee(Employee employee)
    {
        RoleGuard.RequireDataEntry();
        if (string.IsNullOrWhiteSpace(employee.Name)) throw new InvalidOperationException("Employee name is required.");
        _repo.UpsertEmployee(employee);
    }

    public void DeleteEmployee(string id)
    {
        RoleGuard.RequireDataEntry();
        _repo.DeleteEmployee(id);
    }

    public PayrollRun GenerateRun(int month, int year)
    {
        RoleGuard.RequireDataEntry();
        var cfg = LoadConfig();
        var employees = _repo.ListEmployees().Where(e => e.Active).ToList();
        var run = new PayrollRun { Month = month, Year = year, Status = "Draft" };

        foreach (var employee in employees)
            run.Items.Add(PayrollCalculationEngine.Calculate(employee, cfg));

        run.Gross = Currency.Money(run.Items.Sum(i => i.Gross));
        run.TotalPaye = Currency.Money(run.Items.Sum(i => i.Paye));
        run.TotalNssf = Currency.Money(run.Items.Sum(i => i.NssfEmployee));
        run.TotalShif = Currency.Money(run.Items.Sum(i => i.Shif));
        run.TotalAhl = Currency.Money(run.Items.Sum(i => i.AhlEmployee));
        run.Net = Currency.Money(run.Items.Sum(i => i.Net));

        _repo.SaveRun(run);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "PAYROLL_GENERATED", Detail = $"{year}-{month:00} ({employees.Count} employees)", Category = "PAYROLL" });
        return run;
    }

    public void ApproveRun(string runId)
    {
        RoleGuard.RequireFinanceAdmin();
        var run = _repo.GetRun(runId) ?? throw new InvalidOperationException("Payroll run not found.");
        if (run.Status != "Draft") throw new InvalidOperationException("Only draft runs can be approved.");
        run.Status = "Approved";
        _repo.SaveRun(run);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "PAYROLL_APPROVED", Detail = runId, Category = "PAYROLL" });
    }

    public void PostRun(string runId)
    {
        RoleGuard.RequireFinanceAdmin();
        var run = _repo.GetRun(runId) ?? throw new InvalidOperationException("Payroll run not found.");
        if (run.Status != "Approved") throw new InvalidOperationException("Run must be approved before posting.");

        var reference = $"PAYROLL-{run.Year}{run.Month:00}";
        var journal = new JournalEntry
        {
            Date = DateOnly.FromDateTime(DateTime.Now),
            Reference = reference,
            Narration = $"Payroll posted for {run.Year}-{run.Month:00}"
        };
        journal.AddLine(AccountType.SalariesExpense, "SALARIES", run.Gross, 0m, reference);
        journal.AddLine(AccountType.PayePayable, "PAYE", 0m, run.TotalPaye, reference);
        journal.AddLine(AccountType.NssfPayable, "NSSF", 0m, run.TotalNssf, reference);
        journal.AddLine(AccountType.ShifPayable, "SHIF", 0m, run.TotalShif, reference);
        journal.AddLine(AccountType.AhlPayable, "AHL", 0m, run.TotalAhl, reference);
        journal.AddLine(AccountType.CashAtBank, "BANK", 0m, run.Net, reference);
        _engine.Post(journal, CurrentSession.Username, TransactionType.PayrollPost);

        run.Status = "Posted";
        run.PostedBy = CurrentSession.Username;
        run.PostedAt = DateTimeOffset.UtcNow;
        _repo.SaveRun(run);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "PAYROLL_POSTED", Detail = $"{reference} net {run.Net}", Category = "PAYROLL" });
    }

    public void ReverseRun(string runId)
    {
        RoleGuard.RequireFinanceAdmin();
        var run = _repo.GetRun(runId) ?? throw new InvalidOperationException("Payroll run not found.");
        if (run.Status != "Posted") throw new InvalidOperationException("Only posted runs can be reversed.");

        var reference = $"PAYROLL-REV-{run.Year}{run.Month:00}";
        var journal = new JournalEntry
        {
            Date = DateOnly.FromDateTime(DateTime.Now),
            Reference = reference,
            Narration = $"Reversal of {run.Year}-{run.Month:00} payroll"
        };
        journal.AddLine(AccountType.CashAtBank, "BANK", run.Net, 0m, reference);
        journal.AddLine(AccountType.PayePayable, "PAYE", run.TotalPaye, 0m, reference);
        journal.AddLine(AccountType.NssfPayable, "NSSF", run.TotalNssf, 0m, reference);
        journal.AddLine(AccountType.ShifPayable, "SHIF", run.TotalShif, 0m, reference);
        journal.AddLine(AccountType.AhlPayable, "AHL", run.TotalAhl, 0m, reference);
        journal.AddLine(AccountType.SalariesExpense, "SALARIES", 0m, run.Gross, reference);
        _engine.Post(journal, CurrentSession.Username, TransactionType.PayrollReversal);

        run.Status = "Reversed";
        _repo.SaveRun(run);
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "PAYROLL_REVERSED", Detail = reference, Category = "PAYROLL" });
    }

    public List<PayrollRun> ListRuns() => _repo.ListRuns();
}
