using System.Windows.Controls;
using KaroSmart.Wpf.ViewModels;

namespace KaroSmart.Wpf.Views;

public partial class ReceiptsView : UserControl
{
    public ReceiptsView()
    {
        InitializeComponent();
        DataContext = new ReceiptsViewModel();
    }
}
