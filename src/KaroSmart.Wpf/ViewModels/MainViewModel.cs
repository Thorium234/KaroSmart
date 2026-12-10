using System.Windows;
using System.Windows.Controls;
using KaroSmart.Core.Enums;
using KaroSmart.Wpf.Views;

namespace KaroSmart.Wpf.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private UserControl? _currentView;
    private string _currentTitle = "Dashboard";

    public MainViewModel()
    {
        NavigateCommand = new RelayCommand(p => Navigate(p?.ToString() ?? "Dashboard"));
        LogoutCommand = new RelayCommand(_ => Logout());
        Navigate("Dashboard");
    }

    public ICommand NavigateCommand { get; }
    public ICommand LogoutCommand { get; }

    public List<string> NavItems { get; } = new()
    {
        "Dashboard", "Students", "Fees", "Receipts", "Payroll", "Employees",
        "Procurement", "Vouchers", "Banking", "Calendar", "Reports",
        "Audit", "Recycle Bin", "Integrations", "Users", "Settings"
    };

    public UserControl? CurrentView { get => _currentView; private set => SetField(ref _currentView, value); }
    public string CurrentTitle { get => _currentTitle; private set => SetField(ref _currentTitle, value); }
    public string CurrentUserLabel => $"{CurrentSession.DisplayName} ({UserRoles.Canonical(CurrentSession.Role)})";

    public void Navigate(string item)
    {
        CurrentTitle = item;
        CurrentView = item switch
        {
            "Students" => new StudentsView(),
            "Fees" => new FeesView(),
            "Receipts" => new ReceiptsView(),
            "Payroll" => new PayrollView(),
            "Employees" => new EmployeesView(),
            "Procurement" => new ProcurementView(),
            "Vouchers" => new VouchersView(),
            "Banking" => new BankingView(),
            "Calendar" => new CalendarView(),
            "Reports" => new ReportsView(),
            "Audit" => new AuditView(),
            "Recycle Bin" => new RecycleBinView(),
            "Integrations" => new IntegrationsView(),
            "Users" => new UsersView(),
            "Settings" => new SettingsView(),
            _ => new DashboardView()
        };
    }

    private void Logout()
    {
        CurrentSession.SignOut();
        Application.Current.Shutdown();
    }
}
