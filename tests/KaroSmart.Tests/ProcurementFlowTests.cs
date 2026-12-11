using KaroSmart.Core.Enums;
using KaroSmart.Core.Models;
using KaroSmart.Data.Repositories;
using KaroSmart.Services;
using KaroSmart.Services.Procurement;
using Xunit;

namespace KaroSmart.Tests;

public class ProcurementFlowTests : IDisposable
{
    private readonly string _dir;
    private readonly AuditRepository _audit = new();
    private readonly SupplierRepository _suppliers = new();
    private readonly ProcurementRepository _requests = new();
    private readonly TenderRepository _tenders = new();
    private readonly SupplierService _supplierSvc;
    private readonly ProcurementService _requestSvc;
    private readonly TenderService _tenderSvc;

    public ProcurementFlowTests()
    {
        _dir = TestDb.NewTempDirectory();
        TestDb.Initialize(_dir);
        CurrentSession.SignIn("admin", "Admin", UserRole.Admin);
        _supplierSvc = new SupplierService(_suppliers, _audit);
        _requestSvc = new ProcurementService(_requests, _audit);
        _tenderSvc = new TenderService(_tenders, _suppliers, _audit);
    }

    [Fact]
    public void RequestDraftSubmitApproveFlow()
    {
        var request = new ProcurementRequest
        {
            ItemDescription = "Textbooks",
            EstimatedCost = 45_000m,
            RequestedBy = "admin"
        };
        var errors = _requestSvc.CreateRequest(request);
        Assert.Empty(errors);
        Assert.Equal(ProcurementRequestStatus.Draft, request.Status);

        _requestSvc.Submit(request.Id);
        _requestSvc.Approve(request.Id);

        var stored = _requestSvc.List().First(r => r.Id == request.Id);
        Assert.Equal(ProcurementRequestStatus.Approved, stored.Status);
    }

    [Fact]
    public void InvalidRequestReturnsValidationErrors()
    {
        var errors = _requestSvc.CreateRequest(new ProcurementRequest());
        Assert.NotEmpty(errors);
    }

    [Fact]
    public void TenderPublishBidAwardFlow()
    {
        var supplier = _supplierSvc.Add(new Supplier { Name = "Books Ltd" });
        var tender = _tenderSvc.Create("Textbook supply", ProcurementCategory.Supplies, TenderType.Open,
            DateOnly.FromDateTime(DateTime.Now.AddDays(14)), "Year 1-4 novels");
        _tenderSvc.Publish(tender.Id);

        var bid = _tenderSvc.SubmitBid(tender.Id, supplier.Id, 40_000m, "Delivery in 2 weeks");
        _tenderSvc.Close(tender.Id);
        _tenderSvc.EvaluateBid(bid.Id, tender.Id, 80m, 90m);
        var award = _tenderSvc.Award(tender.Id, bid.Id);

        Assert.Equal(TenderStatus.Awarded, _tenderSvc.ListTenders().First(t => t.Id == tender.Id).Status);
        Assert.Equal(40_000m, award.AwardedAmount);
    }

    public void Dispose()
    {
        CurrentSession.SignOut();
        TestDb.Cleanup(_dir);
    }
}
