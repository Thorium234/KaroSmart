using HesabuDeskPro.Core.Money;
using Xunit;

namespace HesabuDeskPro.Tests;

public class MoneyTests
{
    [Theory]
    [InlineData(10.005, 10.01)]
    [InlineData(10.004, 10.00)]
    [InlineData(99.999, 100.00)]
    public void MoneyRoundsToTwoPlaces(decimal raw, decimal expected)
    {
        Assert.Equal(expected, Currency.Money(raw));
    }

    [Fact]
    public void FormatUsesTwoDecimals()
    {
        Assert.Equal("1,250.50", Currency.Format(1250.5m));
    }
}
