using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;
using HesabuDeskPro.Data.Repositories;

namespace HesabuDeskPro.Services;

/// <summary>Seeds canonical voteheads and the default statutory config on first run.</summary>
public sealed class SeedService
{
    private static readonly (string Code, string Name, string Category, AccountType Account)[] CanonicalVoteheads =
    {
        ("BANK_TUITION", "Tuition Fee Bank", "Bank", AccountType.BankTuition),
        ("BANK_BOARDING", "Boarding Fee Bank", "Bank", AccountType.BankBoarding),
        ("BANK_INFRASTRUCTURE", "Infrastructure Bank", "Bank", AccountType.BankInfrastructure),
        ("ARREARS", "Students Arrears", "Receivable", AccountType.AccountsReceivable),
        ("TUITION_FEES", "Tuition Fees Income", "Income", AccountType.TuitionIncome),
        ("BOARDING_FEES", "Boarding Fees Income", "Income", AccountType.BoardingIncome),
        ("ACTIVITY_FEES", "Activity Fees Income", "Income", AccountType.ActivityFees),
        ("FEES_BOARDING_ACTIVITY", "Boarding Activity Fees", "Income", AccountType.FeesBoardingActivity),
        ("GOVT_CAPITATION_TUITION", "Government Capitation Tuition", "Grant", AccountType.GovtCapitationTuition),
        ("INFRA_GRANT", "Infrastructure Grant", "Grant", AccountType.InfrastructureGrant),
        ("TL_MATERIALS", "Teaching & Learning Materials", "Expense", AccountType.TeachingLearningMaterials),
        ("INFRA_EXPANSION", "Infrastructure Expansion", "Expense", AccountType.InfrastructureExpansion),
        ("SALARIES", "Staff Salaries", "Expense", AccountType.SalariesExpense),
    };

    private readonly PayrollRepository _payroll;

    public SeedService(PayrollRepository payroll) => _payroll = payroll;

    public void EnsureSeedData()
    {
        Data.Database.Instance.Write(conn =>
        {
            foreach (var (code, name, category, account) in CanonicalVoteheads)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = """
                    INSERT OR IGNORE INTO voteheads(code, name, category, account_type)
                    VALUES ($c, $n, $cat, $a);
                    """;
                cmd.Parameters.AddWithValue("$c", code);
                cmd.Parameters.AddWithValue("$n", name);
                cmd.Parameters.AddWithValue("$cat", category);
                cmd.Parameters.AddWithValue("$a", account.ToString());
                cmd.ExecuteNonQuery();
            }
        });

        if (string.IsNullOrEmpty(_payroll.LoadConfigJson()))
        {
            var defaults = StatutoryConfig.Default();
            _payroll.SaveConfigJson(System.Text.Json.JsonSerializer.Serialize(defaults));
        }
    }
}
