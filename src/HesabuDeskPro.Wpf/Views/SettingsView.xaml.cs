using System.Windows;
using System.Windows.Controls;
using HesabuDeskPro.Wpf.ViewModels;

namespace HesabuDeskPro.Wpf.Views;

public partial class SettingsView : UserControl
{
    private readonly SettingsViewModel _vm = new();

    public SettingsView()
    {
        InitializeComponent();
        DataContext = _vm;
    }

    private void OnChangePassword(object sender, RoutedEventArgs e)
    {
        _vm.OldPassword = OldBox.Password;
        _vm.NewPassword = NewBox.Password;
        _vm.ChangePasswordCommand.Execute(null);
        OldBox.Password = "";
        NewBox.Password = "";
    }
}
