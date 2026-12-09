using ProductManagement.Cli;
using ProductManagement.Services;

namespace ProductManagement.Tests;

public sealed class RulesTests
{
    [Theory]
    [InlineData("0901 000 001")]
    [InlineData("0901000001")]
    [InlineData("+84 901 000 001")]
    [InlineData("028-3800-0000")]
    [InlineData("0901.000.001")]
    public void CheckPhone_ValidNumbers_ReturnsNull(string phone) => Assert.Null(Rules.CheckPhone(phone));

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("12345")]
    [InlineData("0901 000 001 999 999")]
    [InlineData("09-01")]
    public void CheckPhone_InvalidNumbers_ReturnsError(string phone) => Assert.NotNull(Rules.CheckPhone(phone));

    [Theory]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(1, true)]
    public void CheckPrice_MustBeGreaterThanZero(int price, bool valid) =>
        Assert.Equal(valid, Rules.CheckPrice(price) is null);

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(10, true)]
    public void CheckQuantity_MustNotBeNegative(int quantity, bool valid) =>
        Assert.Equal(valid, Rules.CheckQuantity(quantity) is null);

    [Theory]
    [InlineData("15990000", 15_990_000)]
    [InlineData("15.990.000", 15_990_000)]
    [InlineData("15,990,000", 15_990_000)]
    [InlineData("15 990 000", 15_990_000)]
    [InlineData("1.500", 1_500)]
    public void TryParseMoney_AcceptsCommonFormats(string text, int expected)
    {
        Assert.True(ConsoleIO.TryParseMoney(text, out decimal value));
        Assert.Equal(expected, value);
    }

    [Fact]
    public void TryParseMoney_KeepsDecimalPoint_WhenNotThousandGrouping()
    {
        Assert.True(ConsoleIO.TryParseMoney("1.5", out decimal value));
        Assert.Equal(1.5m, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData("1.50.000")]
    public void TryParseMoney_RejectsInvalidText(string text) => Assert.False(ConsoleIO.TryParseMoney(text, out _));
}
