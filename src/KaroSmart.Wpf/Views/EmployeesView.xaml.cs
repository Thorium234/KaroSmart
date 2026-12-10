using System.Windows.Controls;

namespace KaroSmart.Wpf.Views;

public partial class EmployeesView : UserControl
{
    public EmployeesView()
    {
        InitializeComponent();
        DataContext = new ViewModels.EmployeesViewModel();
    }
}
