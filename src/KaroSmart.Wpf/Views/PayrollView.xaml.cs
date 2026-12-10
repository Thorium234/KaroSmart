using System.Windows.Controls;
using KaroSmart.Wpf.ViewModels;

namespace KaroSmart.Wpf.Views;

public partial class PayrollView : UserControl
{
    public PayrollView()
    {
        InitializeComponent();
        DataContext = new PayrollViewModel();
    }
}
