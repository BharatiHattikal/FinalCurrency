namespace FinalCurrency.Model
{
    public class ErrorResponse
    {
        public string Error { get; init; } = string.Empty;
        public string? Details { get; init; }
    }
}
