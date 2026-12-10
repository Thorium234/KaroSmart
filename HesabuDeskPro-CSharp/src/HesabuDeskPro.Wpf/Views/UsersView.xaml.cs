using System.Windows.Controls;
using HesabuDeskPro.Wpf.ViewModels;

namespace HesabuDeskPro.Wpf.Views;

public partial class UsersView : UserControl
{
    public UsersView()
    {
        InitializeComponent();
        DataContext = new UsersViewModel();
    }
}
