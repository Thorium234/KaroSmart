using System.Collections.ObjectModel;
using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;

namespace KaroSmart.Wpf.ViewModels;

public sealed class FeesViewModel : ViewModelBase
{
    private string _structureName = "";
    private string _academicYear = DateTime.Now.Year.ToString();
    private string _voteheadCode = "";
    private string _voteheadName = "";
    private decimal _amount;
    private string _status = "";
    private FeeStructure? _selected;

    public FeesViewModel()
    {
        Structures = new ObservableCollection<FeeStructure>();
        Arrears = new ObservableCollection<Student>();
        LoadCommand = new RelayCommand(_ => Load());
        AddItemCommand = new RelayCommand(_ => AddItem(), _ => _selected is not null);
        SaveCommand = new RelayCommand(_ => Save());
        DeleteCommand = new RelayCommand(_ => Delete(), _ => _selected is not null);
        Load();
    }

    public ObservableCollection<FeeStructure> Structures { get; }
    public ObservableCollection<Student> Arrears { get; }
    public ICommand LoadCommand { get; }
    public RelayCommand AddItemCommand { get; }
    public ICommand SaveCommand { get; }
    public RelayCommand DeleteCommand { get; }

    public string StructureName { get => _structureName; set => SetField(ref _structureName, value); }
    public string AcademicYear { get => _academicYear; set => SetField(ref _academicYear, value); }
    public string VoteheadCode { get => _voteheadCode; set => SetField(ref _voteheadCode, value); }
    public string VoteheadName { get => _voteheadName; set => SetField(ref _voteheadName, value); }
    public decimal Amount { get => _amount; set => SetField(ref _amount, value); }
    public string Status { get => _status; set => SetField(ref _status, value); }

    public FeeStructure? Selected
    {
        get => _selected;
        set { SetField(ref _selected, value); AddItemCommand.RaiseCanExecuteChanged(); DeleteCommand.RaiseCanExecuteChanged(); }
    }

    public void Load()
    {
        Structures.Clear();
        foreach (var s in AppServices.Fees.ListStructures()) Structures.Add(s);
        Arrears.Clear();
        foreach (var s in AppServices.Fees.Arrears()) Arrears.Add(s);
        Status = $"{Structures.Count} structures; {Arrears.Count} students with arrears.";
    }

    private void AddItem()
    {
        if (_selected is null) return;
        if (string.IsNullOrWhiteSpace(VoteheadCode)) { Status = "Votehead code is required."; return; }
        _selected.Items.Add(new FeeStructureItem
        {
            VoteheadCode = VoteheadCode.Trim(),
            VoteheadName = VoteheadName.Trim(),
            Amount = Amount
        });
        VoteheadCode = VoteheadName = ""; Amount = 0m;
    }

    private void Save()
    {
        try
        {
            var structure = _selected ?? new FeeStructure();
            structure.Name = string.IsNullOrWhiteSpace(structure.Name) ? StructureName.Trim() : structure.Name;
            structure.AcademicYear = AcademicYear.Trim();
            AppServices.Fees.SaveStructure(structure);
            Load();
            Status = "Fee structure saved.";
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Delete()
    {
        if (_selected is null) return;
        try
        {
            AppServices.Fees.DeleteStructure(_selected.Id);
            Load();
            Status = "Structure deleted.";
        }
        catch (Exception ex) { Status = ex.Message; }
    }
}
