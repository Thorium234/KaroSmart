using System.Collections.ObjectModel;
using KaroSmart.Core.Models;

namespace KaroSmart.Wpf.ViewModels;

public sealed class AuditViewModel : ViewModelBase
{
    public ObservableCollection<AuditEntry> Entries { get; } = new();
    public ICommand LoadCommand { get; }
    public string Status { get; private set; } = "";

    public AuditViewModel()
    {
        LoadCommand = new RelayCommand(_ => Load());
        Load();
    }

    public void Load()
    {
        Entries.Clear();
        foreach (var e in AppServices.AuditLog.Recent(500)) Entries.Add(e);
        Status = $"{Entries.Count} latest audit events.";
        OnPropertyChanged(nameof(Status));
    }
}
