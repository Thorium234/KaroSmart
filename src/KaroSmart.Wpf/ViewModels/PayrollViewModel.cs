using System.Collections.ObjectModel;
using System.Globalization;
using KaroSmart.Core.Models;

namespace KaroSmart.Wpf.ViewModels;

public sealed class PayrollViewModel : ViewModelBase
{
    private string _empNumber = "";
    private string _empName = "";
    private string _empDesignation = "";
    private string _empSalary = "";
    private string _month = DateTime.Now.Month.ToString();
    private string _year = DateTime.Now.Year.ToString();
    private string _status = "";
    private PayrollRun? _selectedRun;

    public PayrollViewModel()
    {
        RefreshCommand = new RelayCommand(_ => Refresh());
        AddEmployeeCommand = new RelayCommand(_ => AddEmployee());
        GenerateCommand = new RelayCommand(_ => Generate());
        ApproveCommand = new RelayCommand(_ => Approve(), _ => _selectedRun is { Status: "Draft" });
        PostCommand = new RelayCommand(_ => Post(), _ => _selectedRun is { Status: "Approved" });
        ReverseCommand = new RelayCommand(_ => Reverse(), _ => _selectedRun is { Status: "Posted" });
        Refresh();
    }

    public ObservableCollection<Employee> Employees { get; } = new();
    public ObservableCollection<PayrollRun> Runs { get; } = new();

    public ICommand RefreshCommand { get; }
    public ICommand AddEmployeeCommand { get; }
    public ICommand GenerateCommand { get; }
    public RelayCommand ApproveCommand { get; }
    public RelayCommand PostCommand { get; }
    public RelayCommand ReverseCommand { get; }

    public string EmpNumber { get => _empNumber; set => SetField(ref _empNumber, value); }
    public string EmpName { get => _empName; set => SetField(ref _empName, value); }
    public string EmpDesignation { get => _empDesignation; set => SetField(ref _empDesignation, value); }
    public string EmpSalary { get => _empSalary; set => SetField(ref _empSalary, value); }
    public string MonthText { get => _month; set => SetField(ref _month, value); }
    public string YearText { get => _year; set => SetField(ref _year, value); }
    public string Status { get => _status; set => SetField(ref _status, value); }

    public PayrollRun? SelectedRun
    {
        get => _selectedRun;
        set
        {
            SetField(ref _selectedRun, value);
            ApproveCommand.RaiseCanExecuteChanged();
            PostCommand.RaiseCanExecuteChanged();
            ReverseCommand.RaiseCanExecuteChanged();
        }
    }

    public void Refresh()
    {
        Employees.Clear();
        foreach (var e in AppServices.PayrollSvc.ListEmployees()) Employees.Add(e);
        Runs.Clear();
        foreach (var r in AppServices.PayrollSvc.ListRuns()) Runs.Add(r);
    }

    private void AddEmployee()
    {
        try
        {
            var salary = decimal.Parse(EmpSalary, NumberStyles.Number, CultureInfo.InvariantCulture);
            AppServices.PayrollSvc.UpsertEmployee(new Employee
            {
                Number = EmpNumber.Trim(),
                Name = EmpName.Trim(),
                Designation = EmpDesignation.Trim(),
                BasicSalary = salary
            });
            EmpNumber = EmpName = EmpDesignation = EmpSalary = "";
            Refresh();
            Status = "Employee saved.";
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Generate()
    {
        try
        {
            var month = int.Parse(MonthText);
            var year = int.Parse(YearText);
            var run = AppServices.PayrollSvc.GenerateRun(month, year);
            Status = $"Generated {year}-{month:00}: gross {run.Gross:N2}, net {run.Net:N2}.";
            Refresh();
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Approve()
    {
        if (_selectedRun is null) return;
        try { AppServices.PayrollSvc.ApproveRun(_selectedRun.Id); Status = "Run approved."; Refresh(); }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Post()
    {
        if (_selectedRun is null) return;
        try { AppServices.PayrollSvc.PostRun(_selectedRun.Id); Status = "Run posted to ledger."; Refresh(); }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Reverse()
    {
        if (_selectedRun is null) return;
        try { AppServices.PayrollSvc.ReverseRun(_selectedRun.Id); Status = "Run reversed."; Refresh(); }
        catch (Exception ex) { Status = ex.Message; }
    }
}
