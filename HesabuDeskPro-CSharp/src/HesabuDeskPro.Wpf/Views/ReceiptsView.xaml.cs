using System.Windows.Controls;
using HesabuDeskPro.Wpf.ViewModels;

namespace HesabuDeskPro.Wpf.Views;

public partial class ReceiptsView : UserControl
{
    public ReceiptsView()
    {
        InitializeComponent();
        DataContext = new ReceiptsViewModel();
    }
}
