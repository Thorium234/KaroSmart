using System.Windows.Controls;

namespace KaroSmart.Wpf.Views;

public partial class FeesView : UserControl
{
    public FeesView()
    {
        InitializeComponent();
        DataContext = new ViewModels.FeesViewModel();
    }
}
