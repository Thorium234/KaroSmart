using System.Collections.ObjectModel;
using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;

namespace KaroSmart.Wpf.ViewModels;

public sealed class ProcurementViewModel : ViewModelBase
{
    private string _supplierName = "";
    private string _supplierPhone = "";
    private string _requestDescription = "";
    private decimal _requestCost;
    private string _requestedBy = "";
    private string _tenderTitle = "";
    private string _tenderClosing = "";
    private string _bidSupplierId = "";
    private decimal _bidAmount;
    private string _status = "";

    public ProcurementViewModel()
    {
        Suppliers = new ObservableCollection<Supplier>();
        Requests = new ObservableCollection<ProcurementRequest>();
        Tenders = new ObservableCollection<Tender>();
        Bids = new ObservableCollection<TenderBid>();
        Contracts = new ObservableCollection<Contract>();

        LoadCommand = new RelayCommand(_ => Load());
        AddSupplierCommand = new RelayCommand(_ => AddSupplier());
        CreateRequestCommand = new RelayCommand(_ => CreateRequest());
        SubmitRequestCommand = new RelayCommand(_ => ActOnRequest(true, false));
        ApproveRequestCommand = new RelayCommand(_ => ActOnRequest(false, true));
        CreateTenderCommand = new RelayCommand(_ => CreateTender());
        PublishTenderCommand = new RelayCommand(_ => PublishTender());
        CloseTenderCommand = new RelayCommand(_ => CloseTender());
        SubmitBidCommand = new RelayCommand(_ => SubmitBid());
        AwardBidCommand = new RelayCommand(_ => AwardBid());
        ActivateContractCommand = new RelayCommand(_ => SetContract(true));
        CompleteContractCommand = new RelayCommand(_ => SetContract(false));
        Load();
    }

    public ObservableCollection<Supplier> Suppliers { get; }
    public ObservableCollection<ProcurementRequest> Requests { get; }
    public ObservableCollection<Tender> Tenders { get; }
    public ObservableCollection<TenderBid> Bids { get; }
    public ObservableCollection<Contract> Contracts { get; }

    public ICommand LoadCommand { get; }
    public ICommand AddSupplierCommand { get; }
    public ICommand CreateRequestCommand { get; }
    public ICommand SubmitRequestCommand { get; }
    public ICommand ApproveRequestCommand { get; }
    public ICommand CreateTenderCommand { get; }
    public ICommand PublishTenderCommand { get; }
    public ICommand CloseTenderCommand { get; }
    public ICommand SubmitBidCommand { get; }
    public ICommand AwardBidCommand { get; }
    public ICommand ActivateContractCommand { get; }
    public ICommand CompleteContractCommand { get; }

    public string SupplierName { get => _supplierName; set => SetField(ref _supplierName, value); }
    public string SupplierPhone { get => _supplierPhone; set => SetField(ref _supplierPhone, value); }
    public string RequestDescription { get => _requestDescription; set => SetField(ref _requestDescription, value); }
    public decimal RequestCost { get => _requestCost; set => SetField(ref _requestCost, value); }
    public string RequestedBy { get => _requestedBy; set => SetField(ref _requestedBy, value); }
    public string TenderTitle { get => _tenderTitle; set => SetField(ref _tenderTitle, value); }
    public string TenderClosing { get => _tenderClosing; set => SetField(ref _tenderClosing, value); }
    public string BidSupplierId { get => _bidSupplierId; set => SetField(ref _bidSupplierId, value); }
    public decimal BidAmount { get => _bidAmount; set => SetField(ref _bidAmount, value); }
    public string Status { get => _status; set => SetField(ref _status, value); }

    public Supplier? SelectedSupplier { get; set; }
    public ProcurementRequest? SelectedRequest { get; set; }
    public Tender? SelectedTender { get; set; }
    public TenderBid? SelectedBid { get; set; }
    public Contract? SelectedContract { get; set; }

    public void Load()
    {
        Suppliers.Clear(); foreach (var s in AppServices.SupplierSvc.List()) Suppliers.Add(s);
        Requests.Clear(); foreach (var r in AppServices.ProcurementSvc.List()) Requests.Add(r);
        Tenders.Clear(); foreach (var t in AppServices.TenderSvc.ListTenders()) Tenders.Add(t);
        Contracts.Clear(); foreach (var c in AppServices.ContractSvc.List()) Contracts.Add(c);
        RefreshBids();
        Status = $"{Suppliers.Count} suppliers, {Requests.Count} requests, {Tenders.Count} tenders, {Contracts.Count} contracts.";
    }

    private void RefreshBids()
    {
        Bids.Clear();
        if (SelectedTender is null) return;
        foreach (var b in AppServices.TenderSvc.BidsFor(SelectedTender.Id)) Bids.Add(b);
    }

    private void AddSupplier()
    {
        try { AppServices.SupplierSvc.Add(new Supplier { Name = SupplierName.Trim(), Phone = SupplierPhone.Trim() }); Load(); Status = "Supplier saved."; }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void CreateRequest()
    {
        try
        {
            var errors = AppServices.ProcurementSvc.CreateRequest(new ProcurementRequest
            {
                ItemDescription = RequestDescription.Trim(),
                EstimatedCost = RequestCost,
                RequestedBy = RequestedBy.Trim()
            });
            Status = errors.Count > 0 ? string.Join(" ", errors) : "Draft request created.";
            Load();
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void ActOnRequest(bool submit, bool approve)
    {
        if (SelectedRequest is null) { Status = "Select a request."; return; }
        try
        {
            if (submit) AppServices.ProcurementSvc.Submit(SelectedRequest.Id);
            if (approve) AppServices.ProcurementSvc.Approve(SelectedRequest.Id);
            Load(); Status = submit && approve ? "Submitted and approved." : (submit ? "Submitted." : "Approved.");
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void CreateTender()
    {
        try
        {
            var closing = DateOnly.TryParse(TenderClosing, out var c) ? c : DateOnly.FromDateTime(DateTime.Now.AddDays(28));
            AppServices.TenderSvc.Create(TenderTitle.Trim(), ProcurementCategory.Services, TenderType.Open, closing, "");
            Load(); Status = "Tender draft created.";
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void PublishTender()
    {
        if (SelectedTender is null) return;
        try { AppServices.TenderSvc.Publish(SelectedTender.Id); Load(); Status = "Tender published."; }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void CloseTender()
    {
        if (SelectedTender is null) return;
        try { AppServices.TenderSvc.Close(SelectedTender.Id); Load(); Status = "Tender closed."; }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void SubmitBid()
    {
        if (SelectedTender is null) { Status = "Select a tender."; return; }
        try
        {
            AppServices.TenderSvc.SubmitBid(SelectedTender.Id, BidSupplierId.Trim(), BidAmount, "");
            RefreshBids(); Status = "Bid recorded.";
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void AwardBid()
    {
        if (SelectedTender is null || SelectedBid is null) { Status = "Select a tender and a bid."; return; }
        try
        {
            var award = AppServices.TenderSvc.Award(SelectedTender.Id, SelectedBid.Id);
            AppServices.ContractSvc.CreateFromAward(award, SelectedTender.Title,
                DateOnly.FromDateTime(DateTime.Now), DateOnly.FromDateTime(DateTime.Now.AddYears(1)), award.AwardedAmount);
            Load(); Status = "Bid awarded; draft contract created.";
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void SetContract(bool activate)
    {
        if (SelectedContract is null) { Status = "Select a contract."; return; }
        try
        {
            if (activate) AppServices.ContractSvc.Activate(SelectedContract.Id);
            else AppServices.ContractSvc.Complete(SelectedContract.Id);
            Load(); Status = activate ? "Contract activated." : "Contract completed.";
        }
        catch (Exception ex) { Status = ex.Message; }
    }
}
