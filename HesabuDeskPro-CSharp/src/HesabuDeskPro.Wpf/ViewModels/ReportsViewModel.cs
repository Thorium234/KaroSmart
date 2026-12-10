using System.Collections.ObjectModel;
using System.Windows;
using HesabuDeskPro.Core.Models;
using HesabuDeskPro.Services;
using HesabuDeskPro.Services.Export;
using Microsoft.Win32;

namespace HesabuDeskPro.Wpf.ViewModels;

public sealed class ReportsViewModel : ViewModelBase
{
    private string _status = "";

    public ReportsViewModel()
    {
        TrialBalanceCommand = new RelayCommand(_ => ShowTrialBalance());
        CashbookCommand = new RelayCommand(_ => ShowCashbook());
        BalancesCommand = new RelayCommand(_ => ShowBalances());
        ExportCommand = new RelayCommand(_ => ExportCsv());
        ShowTrialBalance();
    }

    public ObservableCollection<ReportRow> Rows { get; } = new();
    public ObservableCollection<Student> Balances { get; } = new();
    public ICommand TrialBalanceCommand { get; }
    public ICommand CashbookCommand { get; }
    public ICommand BalancesCommand { get; }
    public ICommand ExportCommand { get; }

    public string Status { get => _status; set => SetField(ref _status, value); }

    private void ShowTrialBalance()
    {
        Rows.Clear();
        foreach (var row in AppServices.Reports.TrialBalance()) Rows.Add(row);
        Status = $"Trial balance: {Rows.Count} rows.";
    }

    private void ShowCashbook()
    {
        Rows.Clear();
        foreach (var row in AppServices.Reports.Cashbook()) Rows.Add(row);
        Status = $"Cashbook: {Rows.Count} rows.";
    }

    private void ShowBalances()
    {
        Balances.Clear();
        foreach (var s in AppServices.Reports.StudentBalances()) Balances.Add(s);
        Status = $"Student balances: {Balances.Count} records.";
    }

    private void ExportCsv()
    {
        var dialog = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv", FileName = "report.csv" };
        if (dialog.ShowDialog() != true) return;
        var headers = new[] { "Account", "Votehead", "Debit", "Credit", "Balance" };
        var rows = Rows.Select(r => new object[] { r.Account, r.Votehead, r.Debit, r.Credit, r.Balance });
        CsvExporter.Write(dialog.FileName, headers, rows);
        Status = $"Exported {Rows.Count} rows to {dialog.FileName}";
        MessageBox.Show(Status, "Export complete", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
