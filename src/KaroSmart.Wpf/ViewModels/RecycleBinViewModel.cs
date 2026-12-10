using System.Collections.ObjectModel;
using KaroSmart.Core.Models;

namespace KaroSmart.Wpf.ViewModels;

public sealed class RecycleBinViewModel : ViewModelBase
{
    public ObservableCollection<DeletedStudentRecord> Items { get; } = new();
    public ICommand LoadCommand { get; }
    public ICommand RestoreCommand { get; }
    public ICommand PurgeCommand { get; }

    private string _status = "";
    public string Status { get => _status; set => SetField(ref _status, value); }

    public DeletedStudentRecord? Selected { get; set; }

    public RecycleBinViewModel()
    {
        LoadCommand = new RelayCommand(_ => Load());
        RestoreCommand = new RelayCommand(_ => Restore(), _ => Selected is not null);
        PurgeCommand = new RelayCommand(_ => Purge(), _ => Selected is not null);
        Load();
    }

    public void Load()
    {
        Items.Clear();
        foreach (var item in AppServices.RecycleBin.List()) Items.Add(item);
        Status = $"{Items.Count} recycled record(s).";
    }

    private void Restore()
    {
        if (Selected is null) return;
        try { AppServices.RecycleBin.Restore(Selected.Id); Load(); Status = "Student restored."; }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Purge()
    {
        if (Selected is null) return;
        try { AppServices.RecycleBin.Purge(Selected.Id); Load(); Status = "Record permanently deleted."; }
        catch (Exception ex) { Status = ex.Message; }
    }
}
