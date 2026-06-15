using FinalCurrency.Model;

namespace FinalCurrency.Services
{
    public interface ICurrencyService
    {
        ConversionResponse Convert(string sourceCurrency, string targetCurrency, decimal amount);
    }
}
