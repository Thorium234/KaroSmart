using System.Windows.Controls;

namespace KaroSmart.Wpf.Views;

public partial class CalendarView : UserControl
{
    public CalendarView()
    {
        InitializeComponent();
        DataContext = new ViewModels.CalendarViewModel();
    }
}
