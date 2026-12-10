using System.Windows.Controls;
using KaroSmart.Wpf.ViewModels;

namespace KaroSmart.Wpf.Views;

public partial class StudentsView : UserControl
{
    public StudentsView()
    {
        InitializeComponent();
        DataContext = new StudentsViewModel();
    }
}
