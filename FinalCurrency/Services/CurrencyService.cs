using FinalCurrency.Model;
using FinalCurrency.Options;
using Microsoft.Extensions.Options;

namespace FinalCurrency.Services
{
    public class CurrencyService : ICurrencyService
    {
        private readonly IOptionsMonitor<ExchangeRateOptions> _optionsMonitor;
        private readonly ILogger<CurrencyService> _logger;

        public CurrencyService(IOptionsMonitor<ExchangeRateOptions> optionsMonitor, ILogger<CurrencyService> logger)
        {
            _optionsMonitor = optionsMonitor;
            _logger = logger;
        }

        public ConversionResponse Convert(string sourceCurrency, string targetCurrency, decimal amount)
        {
            if (string.IsNullOrWhiteSpace(sourceCurrency))
                throw new ArgumentException("Source currency must not be empty.", nameof(sourceCurrency));

            if (string.IsNullOrWhiteSpace(targetCurrency))
                throw new ArgumentException("Target currency must not be empty.", nameof(targetCurrency));

            var source = sourceCurrency.Trim().ToUpperInvariant();
            var target = targetCurrency.Trim().ToUpperInvariant();

            if (!ExchangeRateOptions.IsSupportedCurrency(source))
                throw new ArgumentException(
                    $"Currency '{source}' is not supported. Supported currencies: USD, INR, EUR.",
                    nameof(sourceCurrency));

            if (!ExchangeRateOptions.IsSupportedCurrency(target))
                throw new ArgumentException(
                    $"Currency '{target}' is not supported. Supported currencies: USD, INR, EUR.",
                    nameof(targetCurrency));

            if (source == target)
                throw new ArgumentException("Source and target currencies must be different.");

            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than zero.");

            var key = ExchangeRateOptions.RateKey(source, target);

            if (!_optionsMonitor.CurrentValue.TryGetRate(key, out decimal rate))
            {
                _logger.LogWarning("Exchange rate not found for pair {Key}", key);
                throw new ArgumentException($"No exchange rate configured for {source} to {target}.");
            }

            var convertedAmount = Math.Round(amount * rate, 4);

            _logger.LogInformation(
                "Converted {Amount} {Source} to {ConvertedAmount} {Target} (rate: {Rate})",
                amount, source, convertedAmount, target, rate);

            return new ConversionResponse { ExchangeRate = rate, ConvertedAmount = convertedAmount };
        }
    }
}
