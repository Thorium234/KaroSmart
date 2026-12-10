using System.Collections.ObjectModel;
using KaroSmart.Core.Models;

namespace KaroSmart.Wpf.ViewModels;

public sealed class VouchersViewModel : ViewModelBase
{
    private string _creditorName = "";
    private string _creditorPhone = "";
    private string _commitmentCreditorId = "";
    private string _commitmentVotehead = "";
    private decimal _commitmentAmount;
    private string _commitmentDescription = "";
    private string _payee = "";
    private string _voteheadCode = "";
    private decimal _voucherAmount;
    private string _voucherDescription = "";
    private string _status = "";

    public VouchersViewModel()
    {
        Creditors = new ObservableCollection<Creditor>();
        Commitments = new ObservableCollection<Commitment>();
        Vouchers = new ObservableCollection<PaymentVoucher>();
        LoadCommand = new RelayCommand(_ => Load());
        AddCreditorCommand = new RelayCommand(_ => AddCreditor());
        AddCommitmentCommand = new RelayCommand(_ => AddCommitment());
        CreateCommand = new RelayCommand(_ => Create());
        SubmitCommand = new RelayCommand(_ => Act("submit"));
        ApproveCommand = new RelayCommand(_ => Act("approve"));
        RejectCommand = new RelayCommand(_ => Act("reject"));
        PostCommand = new RelayCommand(_ => Act("post"));
        Load();
    }

    public ObservableCollection<Creditor> Creditors { get; }
    public ObservableCollection<Commitment> Commitments { get; }
    public ObservableCollection<PaymentVoucher> Vouchers { get; }

    public ICommand LoadCommand { get; }
    public ICommand AddCreditorCommand { get; }
    public ICommand AddCommitmentCommand { get; }
    public ICommand CreateCommand { get; }
    public ICommand SubmitCommand { get; }
    public ICommand ApproveCommand { get; }
    public ICommand RejectCommand { get; }
    public ICommand PostCommand { get; }

    public string CreditorName { get => _creditorName; set => SetField(ref _creditorName, value); }
    public string CreditorPhone { get => _creditorPhone; set => SetField(ref _creditorPhone, value); }
    public string CommitmentCreditorId { get => _commitmentCreditorId; set => SetField(ref _commitmentCreditorId, value); }
    public string CommitmentVotehead { get => _commitmentVotehead; set => SetField(ref _commitmentVotehead, value); }
    public decimal CommitmentAmount { get => _commitmentAmount; set => SetField(ref _commitmentAmount, value); }
    public string CommitmentDescription { get => _commitmentDescription; set => SetField(ref _commitmentDescription, value); }
    public string Payee { get => _payee; set => SetField(ref _payee, value); }
    public string VoteheadCode { get => _voteheadCode; set => SetField(ref _voteheadCode, value); }
    public decimal VoucherAmount { get => _voucherAmount; set => SetField(ref _voucherAmount, value); }
    public string VoucherDescription { get => _voucherDescription; set => SetField(ref _voucherDescription, value); }
    public string Status { get => _status; set => SetField(ref _status, value); }

    public PaymentVoucher? SelectedVoucher { get; set; }

    public void Load()
    {
        Creditors.Clear(); foreach (var c in AppServices.VoucherSvc.Creditors()) Creditors.Add(c);
        Commitments.Clear(); foreach (var c in AppServices.VoucherSvc.Commitments()) Commitments.Add(c);
        Vouchers.Clear(); foreach (var v in AppServices.VoucherSvc.Vouchers()) Vouchers.Add(v);
        Status = $"{Vouchers.Count} vouchers, {Commitments.Count} commitments, {Creditors.Count} creditors.";
    }

    private void AddCreditor()
    {
        try { AppServices.VoucherSvc.AddCreditor(CreditorName.Trim(), CreditorPhone.Trim(), "", "", ""); Load(); Status = "Creditor saved."; }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void AddCommitment()
    {
        try { AppServices.VoucherSvc.CreateCommitment(CommitmentCreditorId.Trim(), CommitmentVotehead.Trim(), CommitmentAmount, CommitmentDescription.Trim()); Load(); Status = "Commitment recorded."; }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Create()
    {
        try { AppServices.VoucherSvc.CreateVoucher(Payee.Trim(), VoteheadCode.Trim(), VoucherAmount, VoucherDescription.Trim()); Load(); Status = "Draft voucher created."; }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Act(string action)
    {
        if (SelectedVoucher is null) { Status = "Select a voucher."; return; }
        try
        {
            switch (action)
            {
                case "submit": AppServices.VoucherSvc.Submit(SelectedVoucher.Id); break;
                case "approve": AppServices.VoucherSvc.Approve(SelectedVoucher.Id); break;
                case "reject": AppServices.VoucherSvc.Reject(SelectedVoucher.Id); break;
                case "post": AppServices.VoucherSvc.Post(SelectedVoucher.Id); break;
            }
            Load(); Status = $"Voucher {action}ed.";
        }
        catch (Exception ex) { Status = ex.Message; }
    }
}
