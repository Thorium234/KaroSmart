using System.Windows;
using HesabuDeskPro.Wpf.ViewModels;

namespace HesabuDeskPro.Wpf.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _vm = new();

    public LoginWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        _vm.IsSetupMode = !AppServices.Auth.HasAccounts();
        SetupPanel.Visibility = _vm.IsSetupMode ? Visibility.Visible : Visibility.Collapsed;
        _vm.PasswordProvider = () => PasswordBox.Password;
        _vm.OnSuccess = () => { DialogResult = true; Close(); };
    }

    private void OnSubmit(object sender, RoutedEventArgs e)
    {
        _vm.Username = UsernameBox.Text;
        _vm.DisplayName = DisplayNameBox.Text;
        _vm.Submit(PasswordBox.Password);
        StatusText.Text = _vm.StatusMessage;
    }
}
