using System.Collections.ObjectModel;
using HesabuDeskPro.Core.Models;

namespace HesabuDeskPro.Wpf.ViewModels;

public sealed class StudentsViewModel : ViewModelBase
{
    private string _admNo = "";
    private string _fullName = "";
    private string _formClass = "";
    private string _phone = "";
    private string _parentName = "";
    private string _status = "";
    private Student? _selected;

    public StudentsViewModel()
    {
        LoadCommand = new RelayCommand(_ => Load());
        AddCommand = new RelayCommand(_ => Add());
        DeleteCommand = new RelayCommand(_ => Delete(), _ => _selected is not null);
        Load();
    }

    public ObservableCollection<Student> Students { get; } = new();
    public ICommand LoadCommand { get; }
    public ICommand AddCommand { get; }
    public ICommand DeleteCommand { get; }

    public string AdmNo { get => _admNo; set => SetField(ref _admNo, value); }
    public string FullName { get => _fullName; set => SetField(ref _fullName, value); }
    public string FormClass { get => _formClass; set => SetField(ref _formClass, value); }
    public string Phone { get => _phone; set => SetField(ref _phone, value); }
    public string ParentName { get => _parentName; set => SetField(ref _parentName, value); }
    public string Status { get => _status; set => SetField(ref _status, value); }

    public Student? SelectedStudent
    {
        get => _selected;
        set { SetField(ref _selected, value); DeleteCommand.RaiseCanExecuteChanged(); }
    }

    public void Load()
    {
        Students.Clear();
        foreach (var s in AppServices.Student.List()) Students.Add(s);
        Status = $"{Students.Count} students loaded.";
    }

    private void Add()
    {
        try
        {
            var student = new Student
            {
                AdmissionNumber = AdmNo.Trim(),
                FullName = FullName.Trim(),
                FormClass = FormClass.Trim(),
                Phone = Phone.Trim(),
                ParentName = ParentName.Trim(),
                AcademicYear = DateTime.Now.Year.ToString()
            };
            AppServices.Student.Add(student);
            AdmNo = FullName = FormClass = Phone = ParentName = "";
            Load();
            Status = $"Student {student.AdmissionNumber} saved.";
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Delete()
    {
        if (_selected is null) return;
        try
        {
            AppServices.Student.Delete(_selected.Id);
            Load();
            Status = "Student removed.";
        }
        catch (Exception ex) { Status = ex.Message; }
    }
}
