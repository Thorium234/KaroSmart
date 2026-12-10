using System.Windows;
using System.Windows.Controls;
using KaroSmart.Wpf.ViewModels;

namespace KaroSmart.Wpf.Views;

public partial class IntegrationsView : UserControl
{
    private readonly IntegrationsViewModel _vm = new();

    public IntegrationsView()
    {
        InitializeComponent();
        DataContext = _vm;
    }

    private void OnSaveSms(object sender, RoutedEventArgs e)
    {
        _vm.SmsPassword = SmsPasswordBox.Password;
        _vm.SaveSmsCommand.Execute(null);
        SmsPasswordBox.Password = "";
    }
}
