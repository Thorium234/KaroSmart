using System.Windows;
using KaroSmart.Wpf.ViewModels;

namespace KaroSmart.Wpf.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        UserLabel.Text = _vm.CurrentUserLabel;
        StatusText.Text = "Ready. Choose a section from the ribbon above.";

        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.CurrentView))
                RootContent.Content = _vm.CurrentView;
            if (e.PropertyName == nameof(MainViewModel.CurrentTitle))
            {
                TitleText.Text = _vm.CurrentTitle;
                StatusText.Text = $"Open: {_vm.CurrentTitle}";
            }
        };
    }

    private void OnNavigate(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string item })
            _vm.Navigate(item);
    }

    private void OnSignOut(object sender, RoutedEventArgs e) => _vm.LogoutCommand.Execute(null);
}
