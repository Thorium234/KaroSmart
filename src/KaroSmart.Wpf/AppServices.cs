using KaroSmart.Data.Repositories;
using KaroSmart.Services;
using KaroSmart.Services.Accounting;
using KaroSmart.Services.Banking;
using KaroSmart.Services.Budget;
using KaroSmart.Services.Fees;
using KaroSmart.Services.Import;
using KaroSmart.Services.Payroll;
using KaroSmart.Services.Procurement;
using KaroSmart.Services.School;
using KaroSmart.Services.Sms;
using KaroSmart.Services.Sync;
using KaroSmart.Services.Updates;
using KaroSmart.Services.Vouchers;

namespace KaroSmart.Wpf;

/// <summary>Minimal composition root; replaces the Java static Services locator.</summary>
public static class AppServices
{
    // Repositories
    public static UserAccountRepository Users { get; } = new();
    public static StudentRepository Students { get; } = new();
    public static ReceiptRepository Receipts { get; } = new();
    public static LedgerRepository Ledger { get; } = new();
    public static AuditRepository Audit { get; } = new();
    public static PayrollRepository Payroll { get; } = new();
    public static SettingsRepository Settings { get; } = new();
    public static VoteheadRepository Voteheads { get; } = new();
    public static FeeStructureRepository FeeStructures { get; } = new();
    public static StudentLedgerRepository StudentLedger { get; } = new();
    public static SupplierRepository Suppliers { get; } = new();
    public static ProcurementRepository Procurements { get; } = new();
    public static TenderRepository Tenders { get; } = new();
    public static ContractRepository Contracts { get; } = new();
    public static VoucherRepository Vouchers { get; } = new();
    public static BankStatementRepository BankEntries { get; } = new();
    public static ReconciliationRepository Reconciliations { get; } = new();
    public static AssetRepository Assets { get; } = new();
    public static SchoolRepository School { get; } = new();
    public static RecycleBinRepository Trash { get; } = new();

    // Core engines and services
    public static DoubleEntryEngine Engine { get; } = new(Ledger);
    public static AuthService Auth { get; } = new(Users, Audit);
    public static StudentService Student { get; } = new(Students, Audit);
    public static ReceiptService Receipt { get; } = new(Receipts, Students, Engine, Audit);
    public static PayrollService PayrollSvc { get; } = new(Payroll, Engine, Audit);
    public static ReportService Reports { get; } = new(Ledger, Students);
    public static BackupService Backup { get; } = new(Audit);
    public static SeedService Seed { get; } = new(Payroll);
    public static AuditService AuditLog { get; } = new(Audit);
    public static AccountingService Accounting { get; } = new(Engine, Ledger, Audit);
    public static FeeService Fees { get; } = new(FeeStructures, StudentLedger, Students, Engine, Audit);
    public static BudgetService Budgets { get; } = new();
    public static FiscalYearService FiscalYears { get; } = new();
    public static BankReconciliationService Banking { get; } = new(BankEntries, Reconciliations, Ledger, Receipts, Engine, Audit);
    public static SupplierService SupplierSvc { get; } = new(Suppliers, Audit);
    public static ProcurementService ProcurementSvc { get; } = new(Procurements, Audit);
    public static TenderService TenderSvc { get; } = new(Tenders, Suppliers, Audit);
    public static ContractService ContractSvc { get; } = new(Contracts, Tenders, Audit);
    public static VoucherService VoucherSvc { get; } = new(Vouchers, Engine, Budgets, Audit);
    public static EmployeeService EmployeeSvc { get; } = new(Payroll);
    public static AcademicCalendarService CalendarSvc { get; } = new(School, Students, Audit);
    public static RecycleBinService RecycleBin { get; } = new(Trash, Students, Audit);
    public static StudentImportService Imports { get; } = new(Student);
    public static SmsGatewayService Sms { get; } = new(Settings, Audit);
    public static SnapshotSyncService Sync { get; } = new(Backup, Settings);
    public static UpdateCheckerService Updates { get; } = new();
    public static SystemResetService Reset { get; } = new(Audit);
}
