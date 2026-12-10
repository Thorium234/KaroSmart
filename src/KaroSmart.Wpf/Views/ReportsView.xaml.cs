using System.Windows.Controls;
using KaroSmart.Wpf.ViewModels;

namespace KaroSmart.Wpf.Views;

public partial class ReportsView : UserControl
{
    public ReportsView()
    {
        InitializeComponent();
        DataContext = new ReportsViewModel();
    }
}
