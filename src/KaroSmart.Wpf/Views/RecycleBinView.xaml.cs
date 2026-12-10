using System.Windows.Controls;

namespace KaroSmart.Wpf.Views;

public partial class RecycleBinView : UserControl
{
    public RecycleBinView()
    {
        InitializeComponent();
        DataContext = new ViewModels.RecycleBinViewModel();
    }
}
