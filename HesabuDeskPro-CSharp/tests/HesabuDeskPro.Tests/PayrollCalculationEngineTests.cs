using HesabuDeskPro.Core.Models;
using HesabuDeskPro.Services.Payroll;
using Xunit;

namespace HesabuDeskPro.Tests;

public class PayrollCalculationEngineTests
{
    private readonly StatutoryConfig _cfg = StatutoryConfig.Default();

    [Fact]
    public void NssfTierOneOnly()
    {
        var nssf = PayrollCalculationEngine.NssfEmployee(5000m, _cfg);
        Assert.Equal(300m, nssf);
    }

    [Fact]
    public void NssfUsesBothTiers()
    {
        var nssf = PayrollCalculationEngine.NssfEmployee(10000m, _cfg);
        Assert.Equal(600m, nssf); // (7,000 + 3,000) * 6%
    }

    [Fact]
    public void ShifAndAhlApplyToGross()
    {
        Assert.Equal(275m, PayrollCalculationEngine.ShifEmployee(10000m, _cfg));
        Assert.Equal(150m, PayrollCalculationEngine.AhlEmployee(10000m, _cfg));
    }

    [Fact]
    public void LowIncomePayeIsZeroAfterRelief()
    {
        var (paye, relief) = PayrollCalculationEngine.Paye(9400m, _cfg);
        Assert.Equal(0m, paye);
        Assert.True(relief > 0m);
    }

    [Fact]
    public void CalculateItemTotalsAreConsistent()
    {
        var employee = new Employee { Name = "Jane", BasicSalary = 10000m };
        var item = PayrollCalculationEngine.Calculate(employee, _cfg);

        Assert.Equal(item.Gross, item.Paye + item.NssfEmployee + item.Shif + item.AhlEmployee + item.Net);
        Assert.True(item.Net > 0m);
    }
}
