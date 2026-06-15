using FinalCurrency.Model;
using FinalCurrency.Options;
using FinalCurrency.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace FinalCurrency.Tests;

public class CurrencyServiceTests : IDisposable
{
    private readonly Mock<IOptionsMonitor<ExchangeRateOptions>> _optionsMock;
    private readonly Mock<ILogger<CurrencyService>> _loggerMock;
    private readonly CurrencyService _sut;
    private readonly List<string> _envVarsSet = new();

    public CurrencyServiceTests()
    {
        _optionsMock = new Mock<IOptionsMonitor<ExchangeRateOptions>>();
        _loggerMock = new Mock<ILogger<CurrencyService>>();

        _optionsMock.Setup(o => o.CurrentValue).Returns(new ExchangeRateOptions
        {
            USD_TO_INR = 74.00m,
            INR_TO_USD = 0.013m,
            USD_TO_EUR = 0.85m,
            EUR_TO_USD = 1.18m,
            INR_TO_EUR = 0.011m,
            EUR_TO_INR = 88.00m
        });

        _sut = new CurrencyService(_optionsMock.Object, _loggerMock.Object);
    }

    public void Dispose()
    {
        foreach (var key in _envVarsSet)
            Environment.SetEnvironmentVariable(key, null);
    }

    [Theory]
    [InlineData("USD", "INR", 100, 74.00, 7400.0000)]
    [InlineData("INR", "USD", 1000, 0.013, 13.0000)]
    [InlineData("USD", "EUR", 200, 0.85, 170.0000)]
    [InlineData("EUR", "USD", 1, 1.18, 1.1800)]
    [InlineData("INR", "EUR", 500, 0.011, 5.5000)]
    [InlineData("EUR", "INR", 10, 88.00, 880.0000)]
    public void Convert_ValidCurrencyPair_ReturnsCorrectResult(
        string source, string target, decimal amount, decimal expectedRate, decimal expectedConverted)
    {
        var result = _sut.Convert(source, target, amount);
        Assert.Equal(expectedRate, result.ExchangeRate);
        Assert.Equal(expectedConverted, result.ConvertedAmount);
    }

    [Fact]
    public void Convert_CurrencyCodesAreCaseInsensitive()
    {
        var result = _sut.Convert("usd", "inr", 100m);
        Assert.Equal(74.00m, result.ExchangeRate);
        Assert.Equal(7400.0000m, result.ConvertedAmount);
    }

    [Fact]
    public void Convert_VerySmallAmount_ReturnsResult()
    {
        var result = _sut.Convert("USD", "INR", 0.01m);
        Assert.Equal(74.00m, result.ExchangeRate);
        Assert.Equal(0.74m, result.ConvertedAmount);
    }

    [Fact]
    public void Convert_LargeAmount_ScalesCorrectly()
    {
        var result = _sut.Convert("USD", "INR", 1_000_000m);
        Assert.Equal(74_000_000.0000m, result.ConvertedAmount);
    }

    [Fact]
    public void Convert_EnvVarOverridesJsonRate()
    {
        const string key = "USD_TO_INR";
        Environment.SetEnvironmentVariable(key, "81.00");
        _envVarsSet.Add(key);

        var result = _sut.Convert("USD", "INR", 100m);
        Assert.Equal(81.00m, result.ExchangeRate);
        Assert.Equal(8100.0000m, result.ConvertedAmount);
    }

    [Fact]
    public void Convert_EnvVarWithDecimalFraction_ParsedCorrectly()
    {
        const string key = "EUR_TO_USD";
        Environment.SetEnvironmentVariable(key, "1.2345");
        _envVarsSet.Add(key);

        var result = _sut.Convert("EUR", "USD", 100m);
        Assert.Equal(1.2345m, result.ExchangeRate);
    }

    [Theory]
    [InlineData("GBP", "USD")]
    [InlineData("USD", "GBP")]
    [InlineData("JPY", "CNY")]
    public void Convert_UnsupportedCurrency_ThrowsArgumentException(string source, string target)
    {
        var ex = Assert.Throws<ArgumentException>(() => _sut.Convert(source, target, 100m));
        Assert.Contains("not supported", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Convert_SameCurrency_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => _sut.Convert("USD", "USD", 100m));
        Assert.Contains("different", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100.50)]
    public void Convert_NonPositiveAmount_ThrowsArgumentOutOfRangeException(decimal amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _sut.Convert("USD", "INR", amount));
    }

    [Theory]
    [InlineData(null, "USD")]
    [InlineData("USD", null)]
    [InlineData("", "USD")]
    [InlineData("USD", "")]
    [InlineData("   ", "USD")]
    public void Convert_NullOrEmptyCurrency_ThrowsArgumentException(string? source, string? target)
    {
        Assert.Throws<ArgumentException>(() => _sut.Convert(source!, target!, 100m));
    }

    [Fact]
    public void Convert_UsesLatestOptionsMonitorValue()
    {
        var first = new ExchangeRateOptions { USD_TO_INR = 74.00m };
        var second = new ExchangeRateOptions { USD_TO_INR = 83.00m };
        var callCount = 0;
        _optionsMock.Setup(o => o.CurrentValue).Returns(() => ++callCount == 1 ? first : second);

        var r1 = _sut.Convert("USD", "INR", 1m);
        var r2 = _sut.Convert("USD", "INR", 1m);

        Assert.Equal(74.00m, r1.ExchangeRate);
        Assert.Equal(83.00m, r2.ExchangeRate);
    }

    [Fact]
    public void Convert_ResponseHasBothFields()
    {
        var result = _sut.Convert("USD", "INR", 100m);
        Assert.True(result.ExchangeRate > 0);
        Assert.True(result.ConvertedAmount > 0);
    }
}
