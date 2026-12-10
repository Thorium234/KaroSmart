using System.Collections.ObjectModel;
using KaroSmart.Core.Models;

namespace KaroSmart.Wpf.ViewModels;

public sealed class BankingViewModel : ViewModelBase
{
    private string _csvPath = "";
    private string _periodLabel = "";
    private decimal _statementBalance;
    private string _status = "";
    private decimal _bookBalance;

    public BankingViewModel()
    {
        Entries = new ObservableCollection<BankStatementEntry>();
        Reconciliations = new ObservableCollection<BankReconciliationRecord>();
        LoadCommand = new RelayCommand(_ => Load());
        ImportCommand = new RelayCommand(_ => Import());
        MatchCommand = new RelayCommand(_ => Match());
        LockCommand = new RelayCommand(_ => Lock());
        Load();
    }

    public ObservableCollection<BankStatementEntry> Entries { get; }
    public ObservableCollection<BankReconciliationRecord> Reconciliations { get; }

    public ICommand LoadCommand { get; }
    public ICommand ImportCommand { get; }
    public ICommand MatchCommand { get; }
    public ICommand LockCommand { get; }

    public string CsvPath { get => _csvPath; set => SetField(ref _csvPath, value); }
    public string PeriodLabel { get => _periodLabel; set => SetField(ref _periodLabel, value); }
    public decimal StatementBalance { get => _statementBalance; set => SetField(ref _statementBalance, value); }
    public decimal BookBalance { get => _bookBalance; private set => SetField(ref _bookBalance, value); }
    public string Status { get => _status; set => SetField(ref _status, value); }

    public BankStatementEntry? SelectedEntry { get; set; }

    public void Load()
    {
        Entries.Clear(); foreach (var e in AppServices.Banking.Entries()) Entries.Add(e);
        Reconciliations.Clear(); foreach (var r in AppServices.Banking.Reconciliations()) Reconciliations.Add(r);
        BookBalance = AppServices.Banking.BookBalance();
        Status = $"{Entries.Count} statement rows; book balance {BookBalance:N2}.";
    }

    private void Import()
    {
        try { var n = AppServices.Banking.ImportCsv(CsvPath.Trim()); Load(); Status = $"{n} rows imported."; }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Match()
    {
        if (SelectedEntry is null) { Status = "Select an unmatched entry."; return; }
        try { AppServices.Banking.MatchToReceipt(SelectedEntry.Id); Load(); Status = "Matched to a receipt."; }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Lock()
    {
        try
        {
            var record = AppServices.Banking.Lock(PeriodLabel.Trim(), StatementBalance, "Locked from WPF banking screen");
            Load();
            Status = record.Status == Core.Enums.ReconciliationStatus.Locked
                ? $"Reconciliation locked; variance {record.Variance:N2}."
                : $"Variance {record.Variance:N2} exceeds tolerance — reconciliation blocked.";
        }
        catch (Exception ex) { Status = ex.Message; }
    }
}
