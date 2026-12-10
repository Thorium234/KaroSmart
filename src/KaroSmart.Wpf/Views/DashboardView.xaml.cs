using System.Linq;
using System.Windows.Controls;
using KaroSmart.Core.Enums;

namespace KaroSmart.Wpf.Views;

public partial class DashboardView : UserControl
{
    public DashboardView() => InitializeComponent();

    private void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        StudentCount.Text = AppServices.Student.List().Count.ToString();
        ReceiptCount.Text = AppServices.Receipt.Recent(500).Count.ToString();
        LedgerCount.Text = AppServices.Ledger.Recent(5000).Count.ToString();
        PendingCount.Text = AppServices.VoucherSvc.Vouchers()
            .Count(v => v.Status == VoucherStatus.PendingApproval).ToString();

        ChainStatus.Text = AppServices.Engine.VerifyChain()
            ? "Ledger hash chain: verified OK."
            : "Ledger hash chain: verification FAILED — contact finance administrator.";
        RoleStatus.Text = $"Signed in as {CurrentSession.DisplayName} ({UserRoles.Canonical(CurrentSession.Role)}).";
        HintStatus.Text = "Use the ribbon across the top to capture receipts, post vouchers, reconcile the bank, " +
                          "review reports, and run backups or sync from Integrations.";
    }
}
