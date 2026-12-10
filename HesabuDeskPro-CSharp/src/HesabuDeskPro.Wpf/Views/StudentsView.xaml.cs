using System.Windows.Controls;
using HesabuDeskPro.Wpf.ViewModels;

namespace HesabuDeskPro.Wpf.Views;

public partial class StudentsView : UserControl
{
    public StudentsView()
    {
        InitializeComponent();
        DataContext = new StudentsViewModel();
    }
}
