using KaroSmart.Core.Models;
using KaroSmart.Data;
using KaroSmart.Data.Repositories;

namespace KaroSmart.Services;

/// <summary>
/// Administrative wipe of transactional/student data while keeping staff accounts,
/// voteheads, settings, and employees. Port of service/setup/SystemResetService.java.
/// </summary>
public sealed class SystemResetService
{
    private readonly AuditRepository _audit;

    public SystemResetService(AuditRepository audit) => _audit = audit;

    public string ResetTransactionalData()
    {
        RoleGuard.RequireAdministrator();
        var tables = new[]
        {
            "financial_transactions", "ledger_entries", "receipt_lines", "fee_allocations",
            "receipts", "receipt_sequence", "payroll_items", "payroll_runs",
            "student_fee_ledger", "student_term_balances", "bank_statement_entries",
            "bank_reconciliations", "commitments", "payment_vouchers"
        };
        Database.Instance.Write(conn =>
        {
            foreach (var table in tables)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = $"DELETE FROM {table};";
                cmd.ExecuteNonQuery();
            }
            using var students = conn.CreateCommand();
            students.CommandText = "DELETE FROM students;";
            students.ExecuteNonQuery();
        });
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "SYSTEM_RESET", Detail = "Transactional data and students cleared; accounts and configuration retained", Category = "SYSTEM" });
        return "Transactional data cleared. User accounts, voteheads, settings and employees were retained.";
    }
}
