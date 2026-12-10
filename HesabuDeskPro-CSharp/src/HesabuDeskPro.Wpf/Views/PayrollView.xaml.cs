using System.Windows.Controls;
using HesabuDeskPro.Wpf.ViewModels;

namespace HesabuDeskPro.Wpf.Views;

public partial class PayrollView : UserControl
{
    public PayrollView()
    {
        InitializeComponent();
        DataContext = new PayrollViewModel();
    }
}
