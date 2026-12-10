using KaroSmart.Core.Enums;
using KaroSmart.Data.Repositories;
using KaroSmart.Services;
using KaroSmart.Services.Accounting;
using KaroSmart.Services.Budget;
using KaroSmart.Services.Vouchers;
using Xunit;

namespace KaroSmart.Tests;

public class VoucherServiceTests : IDisposable
{
    private readonly string _dir;
    private readonly VoucherRepository _repo = new();
    private readonly AuditRepository _audit = new();
    private readonly VoucherService _vouchers;

    public VoucherServiceTests()
    {
        _dir = TestDb.NewTempDirectory();
        TestDb.Initialize(_dir);
        CurrentSession.SignIn("admin", "Admin", UserRole.Admin);
        _vouchers = new VoucherService(_repo, new DoubleEntryEngine(new LedgerRepository()), new BudgetService(), _audit);
    }

    [Fact]
    public void WorkflowDraftToPostBalancesLedger()
    {
        var voucher = _vouchers.CreateVoucher("Stationery Ltd", "TL_MATERIALS", 3_500m, "Office supplies");
        _vouchers.Submit(voucher.Id);
        _vouchers.Approve(voucher.Id);
        _vouchers.Post(voucher.Id);

        var stored = _vouchers.Vouchers().First(v => v.Id == voucher.Id);
        Assert.Equal(VoucherStatus.Posted, stored.Status);
        Assert.NotNull(stored.PostedBy);
        Assert.NotEmpty(new LedgerRepository().Recent(100));
    }

    [Fact]
    public void ViewerCannotCreateVoucher()
    {
        CurrentSession.SignIn("viewer", "Viewer", UserRole.Viewer);
        Assert.Throws<AuthorizationException>(() => _vouchers.CreateVoucher("X", "SALARIES", 100m, "x"));
    }

    [Fact]
    public void NegativeAmountIsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => _vouchers.CreateVoucher("X", "SALARIES", -1m, "x"));
    }

    public void Dispose()
    {
        CurrentSession.SignOut();
        TestDb.Cleanup(_dir);
    }
}
