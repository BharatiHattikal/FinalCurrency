using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FinalCurrency.Model;
using FinalCurrency.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace FinalCurrency.Tests;

public class CurrencyControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly Mock<ICurrencyService> _serviceMock = new();
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public CurrencyControllerTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services.AddScoped<ICurrencyService>(_ => _serviceMock.Object)));
    }

    private HttpClient CreateClient() => _factory.CreateClient();

    [Fact]
    public async Task Convert_ValidRequest_Returns200()
    {
        _serviceMock.Setup(s => s.Convert("USD", "INR", 100m))
            .Returns(new ConversionResponse { ExchangeRate = 74m, ConvertedAmount = 7400m });

        var resp = await CreateClient().GetAsync("/convert?sourceCurrency=USD&targetCurrency=INR&amount=100");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<ConversionResponse>(JsonOpts);
        Assert.NotNull(body);
        Assert.Equal(74m, body!.ExchangeRate);
        Assert.Equal(7400m, body.ConvertedAmount);
    }

    [Fact]
    public async Task Convert_MissingSourceCurrency_Returns400()
    {
        var resp = await CreateClient().GetAsync("/convert?targetCurrency=INR&amount=100");
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("sourceCurrency", await ReadErrorTextAsync(resp), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Convert_MissingTargetCurrency_Returns400()
    {
        var resp = await CreateClient().GetAsync("/convert?sourceCurrency=USD&amount=100");
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("targetCurrency", await ReadErrorTextAsync(resp), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Convert_MissingAmount_Returns400()
    {
        var resp = await CreateClient().GetAsync("/convert?sourceCurrency=USD&targetCurrency=INR");
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("amount", await ReadErrorTextAsync(resp), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Convert_NonNumericAmount_Returns400()
    {
        var resp = await CreateClient().GetAsync("/convert?sourceCurrency=USD&targetCurrency=INR&amount=abc");
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Convert_UnsupportedCurrency_Returns400()
    {
        _serviceMock.Setup(s => s.Convert(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<decimal>()))
            .Throws(new ArgumentException("Currency 'GBP' is not supported."));

        var resp = await CreateClient().GetAsync("/convert?sourceCurrency=GBP&targetCurrency=USD&amount=100");
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var text = await resp.Content.ReadAsStringAsync();
        Assert.Contains("GBP", text);
    }

    [Fact]
    public async Task Convert_NegativeAmount_Returns400()
    {
        _serviceMock.Setup(s => s.Convert(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<decimal>()))
            .Throws(new ArgumentOutOfRangeException("amount", "Amount must be greater than zero."));

        var resp = await CreateClient().GetAsync("/convert?sourceCurrency=USD&targetCurrency=INR&amount=-10");
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Convert_SameCurrency_Returns400()
    {
        _serviceMock.Setup(s => s.Convert(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<decimal>()))
            .Throws(new ArgumentException("Source and target currencies must be different."));

        var resp = await CreateClient().GetAsync("/convert?sourceCurrency=USD&targetCurrency=USD&amount=100");
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    private static async Task<string> ReadErrorTextAsync(HttpResponseMessage resp)
    {
        var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
        if (doc.RootElement.TryGetProperty("error", out var e)) return e.GetString() ?? "";
        if (doc.RootElement.TryGetProperty("details", out var d)) return d.GetString() ?? "";
        return doc.RootElement.GetRawText();
    }
}
