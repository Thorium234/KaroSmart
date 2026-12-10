using HesabuDeskPro.Data.Repositories;
using HesabuDeskPro.Services;
using HesabuDeskPro.Services.Accounting;
using HesabuDeskPro.Services.Payroll;

namespace HesabuDeskPro.Wpf;

/// <summary>Minimal composition root; replaces the Java static Services locator.</summary>
public static class AppServices
{
    public static UserAccountRepository Users { get; } = new();
    public static StudentRepository Students { get; } = new();
    public static ReceiptRepository Receipts { get; } = new();
    public static LedgerRepository Ledger { get; } = new();
    public static AuditRepository Audit { get; } = new();
    public static PayrollRepository Payroll { get; } = new();
    public static SettingsRepository Settings { get; } = new();

    public static DoubleEntryEngine Engine { get; } = new(Ledger);
    public static AuthService Auth { get; } = new(Users, Audit);
    public static StudentService Student { get; } = new(Students, Audit);
    public static ReceiptService Receipt { get; } = new(Receipts, Students, Engine, Audit);
    public static PayrollService PayrollSvc { get; } = new(Payroll, Engine, Audit);
    public static ReportService Reports { get; } = new(Ledger, Students);
    public static BackupService Backup { get; } = new(Audit);
    public static SeedService Seed { get; } = new(Payroll);
    public static AuditService AuditLog { get; } = new(Audit);
}
