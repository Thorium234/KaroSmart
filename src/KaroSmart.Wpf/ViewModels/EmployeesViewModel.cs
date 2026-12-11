using System.Collections.ObjectModel;
using KaroSmart.Core.Models;

namespace KaroSmart.Wpf.ViewModels;

public sealed class EmployeesViewModel : ViewModelBase
{
    private string _number = "";
    private string _name = "";
    private string _designation = "";
    private decimal _basicSalary;
    private string _status = "";

    public EmployeesViewModel()
    {
        Employees = new ObservableCollection<Employee>();
        LoadCommand = new RelayCommand(_ => Load());
        SaveCommand = new RelayCommand(_ => Save());
        DeleteCommand = new RelayCommand(_ => Delete(), _ => Selected is not null);
        Load();
    }

    public ObservableCollection<Employee> Employees { get; }
    public ICommand LoadCommand { get; }
    public ICommand SaveCommand { get; }
    public RelayCommand DeleteCommand { get; }

    public string Number { get => _number; set => SetField(ref _number, value); }
    public string Name { get => _name; set => SetField(ref _name, value); }
    public string Designation { get => _designation; set => SetField(ref _designation, value); }
    public decimal BasicSalary { get => _basicSalary; set => SetField(ref _basicSalary, value); }
    public string Status { get => _status; set => SetField(ref _status, value); }

    public Employee? Selected
    {
        get => _selected;
        set { _selected = value; DeleteCommand.RaiseCanExecuteChanged(); if (value is not null) { Number = value.Number; Name = value.Name; Designation = value.Designation; BasicSalary = value.BasicSalary; } }
    }
    private Employee? _selected;

    public void Load()
    {
        Employees.Clear();
        foreach (var e in AppServices.EmployeeSvc.List()) Employees.Add(e);
        Status = $"{Employees.Count} employees.";
    }

    private void Save()
    {
        try
        {
            var employee = new Employee { Number = Number.Trim(), Name = Name.Trim(), Designation = Designation.Trim(), BasicSalary = BasicSalary };
            if (_selected is not null) { employee.Id = _selected.Id; AppServices.EmployeeSvc.Update(employee); }
            else AppServices.EmployeeSvc.Add(employee);
            Number = Name = Designation = ""; BasicSalary = 0m;
            Load(); Status = "Employee saved.";
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Delete()
    {
        if (_selected is null) return;
        try { AppServices.EmployeeSvc.Delete(_selected.Id); Load(); Status = "Employee removed."; }
        catch (Exception ex) { Status = ex.Message; }
    }
}
