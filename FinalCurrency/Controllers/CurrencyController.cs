using FinalCurrency.Model;
using FinalCurrency.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinalCurrency.Controllers
{
    [ApiController]
    [Route("")]
    public class CurrencyController : ControllerBase
    {
        private readonly ICurrencyService _currencyService;
        private readonly ILogger<CurrencyController> _logger;

        public CurrencyController(ICurrencyService currencyService, ILogger<CurrencyController> logger)
        {
            _currencyService = currencyService;
            _logger = logger;
        }

        [HttpGet("convert")]
        [ProducesResponseType(typeof(ConversionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        public IActionResult Convert(
            [FromQuery] string? sourceCurrency,
            [FromQuery] string? targetCurrency,
            [FromQuery] decimal? amount)
        {
            if (string.IsNullOrWhiteSpace(sourceCurrency))
                return BadRequest(new ErrorResponse { Error = "Missing parameter: 'sourceCurrency' is required." });

            if (string.IsNullOrWhiteSpace(targetCurrency))
                return BadRequest(new ErrorResponse { Error = "Missing parameter: 'targetCurrency' is required." });

            if (amount is null)
                return BadRequest(new ErrorResponse { Error = "Missing parameter: 'amount' is required." });

            try
            {
                var result = _currencyService.Convert(sourceCurrency, targetCurrency, amount.Value);
                return Ok(result);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                _logger.LogWarning("Invalid amount: {Message}", ex.Message);
                return BadRequest(new ErrorResponse { Error = "Invalid amount.", Details = ex.Message });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Invalid request: {Message}", ex.Message);
                return BadRequest(new ErrorResponse { Error = "Invalid request.", Details = ex.Message });
            }
        }
    }

}
