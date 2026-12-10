using System.Windows.Controls;

namespace KaroSmart.Wpf.Views;

public partial class AuditView : UserControl
{
    public AuditView()
    {
        InitializeComponent();
        DataContext = new ViewModels.AuditViewModel();
    }
}
