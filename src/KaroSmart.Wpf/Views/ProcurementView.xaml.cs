using System.Windows.Controls;

namespace KaroSmart.Wpf.Views;

public partial class ProcurementView : UserControl
{
    public ProcurementView()
    {
        InitializeComponent();
        DataContext = new ViewModels.ProcurementViewModel();
    }
}
