using System.Windows.Controls;

namespace KaroSmart.Wpf.Views;

public partial class VouchersView : UserControl
{
    public VouchersView()
    {
        InitializeComponent();
        DataContext = new ViewModels.VouchersViewModel();
    }
}
