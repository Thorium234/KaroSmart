using System.Collections.ObjectModel;
using System.Globalization;
using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;

namespace HesabuDeskPro.Wpf.ViewModels;

public sealed class ReceiptsViewModel : ViewModelBase
{
    private string _admNo = "";
    private string _amountText = "";
    private string _reference = "";
    private string _selectedMode = "Cash";
    private string _status = "";

    public ReceiptsViewModel()
    {
        Modes = Enum.GetNames<PaymentMode>().ToList();
        CaptureCommand = new RelayCommand(_ => Capture());
        LoadCommand = new RelayCommand(_ => Load());
        Load();
    }

    public ObservableCollection<Receipt> Receipts { get; } = new();
    public List<string> Modes { get; }
    public ICommand CaptureCommand { get; }
    public ICommand LoadCommand { get; }

    public string AdmNo { get => _admNo; set => SetField(ref _admNo, value); }
    public string AmountText { get => _amountText; set => SetField(ref _amountText, value); }
    public string Reference { get => _reference; set => SetField(ref _reference, value); }
    public string SelectedMode { get => _selectedMode; set => SetField(ref _selectedMode, value); }
    public string Status { get => _status; set => SetField(ref _status, value); }

    public void Load()
    {
        Receipts.Clear();
        foreach (var r in AppServices.Receipt.Recent(200)) Receipts.Add(r);
    }

    private void Capture()
    {
        try
        {
            var student = AppServices.Student.FindByAdmNo(AdmNo.Trim())
                ?? throw new InvalidOperationException("Student admission number not found.");
            if (!decimal.TryParse(AmountText, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) || amount <= 0)
                throw new InvalidOperationException("Enter a positive amount.");
            var mode = Enum.Parse<PaymentMode>(SelectedMode);
            var receipt = AppServices.Receipt.Capture(student.Id, mode, amount, Reference.Trim(), CurrentSession.Username);
            Status = $"Posted {receipt.ReceiptNumber} — {receipt.Amount:N2} KES for {student.FullName}.";
            AdmNo = AmountText = Reference = "";
            Load();
        }
        catch (Exception ex) { Status = ex.Message; }
    }
}
