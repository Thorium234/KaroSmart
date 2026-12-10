using HesabuDeskPro.Services.Accounting;
using Xunit;

namespace HesabuDeskPro.Tests;

public class ReceiptAllocationEngineTests
{
    [Fact]
    public void ExistingAdvanceAppliesBeforeFreshCash()
    {
        var dues = new List<FeeDue> { new("TUITION", "Tuition", 100m) };
        var result = ReceiptAllocationEngine.Allocate(dues, existingAdvance: 30m, payment: 80m);

        Assert.Equal(100m, result.AppliedToDues);
        Assert.Equal(10m, result.RemainingAdvance);
        Assert.Single(result.Allocations);
        Assert.Equal(100m, result.Allocations[0].Applied);
    }

    [Fact]
    public void CashSplitsAcrossDuesByCodeOrder()
    {
        var dues = new List<FeeDue>
        {
            new("ACTIVITY", "Activity fees", 40m),
            new("BOARDING", "Boarding", 90m),
            new("TUITION", "Tuition", 200m)
        };
        var result = ReceiptAllocationEngine.Allocate(dues, 0m, 150m);

        Assert.Equal(150m, result.AppliedToDues);
        Assert.Equal(0m, result.RemainingAdvance);
        Assert.Equal(40m, result.Allocations.First(a => a.Code == "ACTIVITY").Applied);
        Assert.Equal(90m, result.Allocations.First(a => a.Code == "BOARDING").Applied);
        Assert.Equal(20m, result.Allocations.First(a => a.Code == "TUITION").Applied);
    }

    [Fact]
    public void OverpaymentBecomesAdvance()
    {
        var dues = new List<FeeDue> { new("TUITION", "Tuition", 100m) };
        var result = ReceiptAllocationEngine.Allocate(dues, 0m, 140m);

        Assert.Equal(100m, result.AppliedToDues);
        Assert.Equal(40m, result.RemainingAdvance);
    }
}
