using System.Windows.Controls;
using HesabuDeskPro.Core.Enums;

namespace HesabuDeskPro.Wpf.Views;

public partial class DashboardView : UserControl
{
    public DashboardView() => InitializeComponent();

    private void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        StudentCount.Text = AppServices.Student.List().Count.ToString();
        ReceiptCount.Text = AppServices.Receipt.Recent(500).Count.ToString();
        LedgerCount.Text = AppServices.Ledger.Recent(5000).Count.ToString();
        ChainStatus.Text = AppServices.Engine.VerifyChain()
            ? "Ledger hash chain: verified OK."
            : "Ledger hash chain: verification FAILED — contact finance administrator.";
        RoleStatus.Text = $"Signed in as {CurrentSession.DisplayName} ({UserRoles.Canonical(CurrentSession.Role)}).";
    }
}
