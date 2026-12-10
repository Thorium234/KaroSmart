using System.Windows.Controls;

namespace KaroSmart.Wpf.Views;

public partial class BankingView : UserControl
{
    public BankingView()
    {
        InitializeComponent();
        DataContext = new ViewModels.BankingViewModel();
    }
}
