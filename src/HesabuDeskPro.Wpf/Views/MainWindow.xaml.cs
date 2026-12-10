using System.Windows;
using System.Windows.Controls;
using HesabuDeskPro.Wpf.ViewModels;

namespace HesabuDeskPro.Wpf.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        NavList.ItemsSource = _vm.NavItems;
        NavList.SelectedIndex = 0;
        UserLabel.Text = _vm.CurrentUserLabel;
        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.CurrentView))
                RootContent.Content = _vm.CurrentView;
            if (e.PropertyName == nameof(MainViewModel.CurrentTitle))
                TitleText.Text = _vm.CurrentTitle;
        };
    }

    private void OnNavChanged(object sender, SelectionChangedEventArgs e)
    {
        if (NavList.SelectedItem is string item) _vm.Navigate(item);
    }

    private void OnSignOut(object sender, RoutedEventArgs e) => _vm.LogoutCommand.Execute(null);
}
