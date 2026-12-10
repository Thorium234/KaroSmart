using System.Windows.Controls;
using HesabuDeskPro.Wpf.ViewModels;

namespace HesabuDeskPro.Wpf.Views;

public partial class ReportsView : UserControl
{
    public ReportsView()
    {
        InitializeComponent();
        DataContext = new ReportsViewModel();
    }
}
