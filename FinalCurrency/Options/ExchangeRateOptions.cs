namespace FinalCurrency.Options
{
    public class ExchangeRateOptions
    {
        public decimal USD_TO_INR { get; set; }
        public decimal INR_TO_USD { get; set; }
        public decimal USD_TO_EUR { get; set; }
        public decimal EUR_TO_USD { get; set; }
        public decimal INR_TO_EUR { get; set; }
        public decimal EUR_TO_INR { get; set; }

        private static readonly HashSet<string> SupportedCurrencies =
            new(StringComparer.OrdinalIgnoreCase) { "USD", "INR", "EUR" };

        public static bool IsSupportedCurrency(string currency) =>
            SupportedCurrencies.Contains(currency);

        public static string RateKey(string source, string target) =>
            $"{source.ToUpperInvariant()}_TO_{target.ToUpperInvariant()}";

        public bool TryGetRate(string key, out decimal rate)
        {
            var envValue = Environment.GetEnvironmentVariable(key);
            if (!string.IsNullOrWhiteSpace(envValue) &&
                decimal.TryParse(envValue, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out decimal envRate))
            {
                rate = envRate;
                return true;
            }

            rate = key switch
            {
                "USD_TO_INR" => USD_TO_INR,
                "INR_TO_USD" => INR_TO_USD,
                "USD_TO_EUR" => USD_TO_EUR,
                "EUR_TO_USD" => EUR_TO_USD,
                "INR_TO_EUR" => INR_TO_EUR,
                "EUR_TO_INR" => EUR_TO_INR,
                _ => 0
            };

            bool isKnownKey = key is "USD_TO_INR" or "INR_TO_USD" or "USD_TO_EUR"
                                   or "EUR_TO_USD" or "INR_TO_EUR" or "EUR_TO_INR";
            return isKnownKey;
        }
    }
}
